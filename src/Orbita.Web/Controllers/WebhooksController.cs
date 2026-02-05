using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Infrastructure.Data;
using Stripe;
using Stripe.Checkout;

namespace Orbita.Web.Controllers;

[Route("webhooks")]
[ApiController]
[RequestSizeLimit(65536)]
public class WebhooksController : ControllerBase
{
    private readonly OrbitaDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(OrbitaDbContext db, IConfiguration config, ILogger<WebhooksController> logger)
    {
        _db = db;
        _config = config;
        _logger = logger;
    }

    [HttpPost("stripe")]
    public async Task<IActionResult> StripeWebhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var webhookSecret = _config["Stripe:WebhookSecret"];

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                webhookSecret);
        }
        catch (StripeException ex)
        {
            _logger.LogWarning("Stripe webhook signature verification failed: {Message}", ex.Message);
            return BadRequest("Invalid signature.");
        }

        _logger.LogInformation("Stripe webhook received: {EventType} ({EventId})", stripeEvent.Type, stripeEvent.Id);

        switch (stripeEvent.Type)
        {
            case "checkout.session.completed":
                await HandleCheckoutSessionCompleted(stripeEvent);
                break;

            case "customer.subscription.updated":
                await HandleSubscriptionUpdated(stripeEvent);
                break;

            case "customer.subscription.deleted":
                await HandleSubscriptionDeleted(stripeEvent);
                break;

            case "invoice.payment_succeeded":
                _logger.LogInformation("Invoice payment succeeded for event {EventId}.", stripeEvent.Id);
                break;

            case "invoice.payment_failed":
                await HandleInvoicePaymentFailed(stripeEvent);
                break;

            default:
                _logger.LogInformation("Unhandled Stripe event type: {EventType}", stripeEvent.Type);
                break;
        }

        return Ok();
    }

    private async Task HandleCheckoutSessionCompleted(Event stripeEvent)
    {
        var session = stripeEvent.Data.Object as Session;
        if (session is null) return;

        var metadata = session.Metadata;
        if (!metadata.TryGetValue("tenantId", out var tenantIdStr) || !int.TryParse(tenantIdStr, out var tenantId))
        {
            _logger.LogWarning("checkout.session.completed missing tenantId metadata.");
            return;
        }

        // Determine if this is a subscription checkout or a credit pack purchase
        if (session.Mode == "subscription")
        {
            await HandleSubscriptionCheckout(tenantId, session, metadata);
        }
        else if (session.Mode == "payment")
        {
            await HandleCreditPackCheckout(tenantId, metadata, session.PaymentIntentId);
        }
    }

    private async Task HandleSubscriptionCheckout(int tenantId, Stripe.Checkout.Session session, Dictionary<string, string> metadata)
    {
        if (!metadata.TryGetValue("planId", out var planIdStr) || !int.TryParse(planIdStr, out var planId))
        {
            _logger.LogWarning("Subscription checkout missing planId metadata for tenant {TenantId}.", tenantId);
            return;
        }

        var plan = await _db.Plans.FindAsync(planId);
        if (plan is null)
        {
            _logger.LogWarning("Plan {PlanId} not found during webhook processing.", planId);
            return;
        }

        // Update or create subscription
        var subscription = await _db.TenantSubscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId);

        if (subscription is null)
        {
            subscription = new TenantSubscription
            {
                TenantId = tenantId,
                PlanId = planId,
                StripeCustomerId = session.CustomerId,
                StripeSubscriptionId = session.SubscriptionId,
                Status = SubscriptionStatus.Active,
                CurrentPeriodStart = DateTime.UtcNow,
                CurrentPeriodEnd = DateTime.UtcNow.AddMonths(1),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.TenantSubscriptions.Add(subscription);
        }
        else
        {
            // Idempotency: if already processed this subscription, skip
            if (subscription.StripeSubscriptionId == session.SubscriptionId)
            {
                _logger.LogInformation("Subscription {SubId} already processed for tenant {TenantId}.", session.SubscriptionId, tenantId);
                return;
            }

            subscription.PlanId = planId;
            subscription.StripeCustomerId = session.CustomerId;
            subscription.StripeSubscriptionId = session.SubscriptionId;
            subscription.Status = SubscriptionStatus.Active;
            subscription.CurrentPeriodStart = DateTime.UtcNow;
            subscription.CurrentPeriodEnd = DateTime.UtcNow.AddMonths(1);
            subscription.UpdatedAt = DateTime.UtcNow;
        }

        // Reset plan state for new plan
        var planState = await _db.TenantPlanStates
            .FirstOrDefaultAsync(ps => ps.TenantId == tenantId);

        var now = DateTime.UtcNow;

        if (planState is null)
        {
            planState = new TenantPlanState
            {
                TenantId = tenantId,
                PlanId = planId,
                CharactersUsedThisMonth = 0,
                CharactersRemainingThisMonth = plan.MonthlyCharacterLimit,
                MonthResetDate = new DateTime(now.Year, now.Month, 1).AddMonths(1)
            };
            _db.TenantPlanStates.Add(planState);
        }
        else
        {
            planState.PlanId = planId;
            planState.CharactersUsedThisMonth = 0;
            planState.CharactersRemainingThisMonth = plan.MonthlyCharacterLimit;
            planState.MonthResetDate = new DateTime(now.Year, now.Month, 1).AddMonths(1);
        }

        // Audit log
        _db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenantId,
            Action = AuditAction.PlanChanged,
            Details = $"Upgraded to {plan.Name} plan via Stripe Checkout.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        _logger.LogInformation("Tenant {TenantId} upgraded to plan {PlanName} ({PlanId}).", tenantId, plan.Name, planId);
    }

    private async Task HandleCreditPackCheckout(int tenantId, Dictionary<string, string> metadata, string? paymentIntentId)
    {
        if (!metadata.TryGetValue("provider", out var providerStr)
            || !Enum.TryParse<TranslationProvider>(providerStr, out var provider)
            || !metadata.TryGetValue("characterAmount", out var charAmountStr)
            || !long.TryParse(charAmountStr, out var characterAmount)
            || !metadata.TryGetValue("priceUsd", out var priceStr)
            || !decimal.TryParse(priceStr, out var priceUsd))
        {
            _logger.LogWarning("Credit pack checkout missing metadata for tenant {TenantId}.", tenantId);
            return;
        }

        // Idempotency: check if this payment intent was already processed
        if (!string.IsNullOrEmpty(paymentIntentId))
        {
            var existing = await _db.CreditPackPurchases
                .AnyAsync(c => c.StripePaymentIntentId == paymentIntentId);
            if (existing)
            {
                _logger.LogInformation("Credit pack payment {PaymentIntentId} already processed.", paymentIntentId);
                return;
            }
        }

        // Record purchase
        _db.CreditPackPurchases.Add(new CreditPackPurchase
        {
            TenantId = tenantId,
            Provider = provider,
            CharacterAmount = characterAmount,
            PriceUsd = priceUsd,
            StripePaymentIntentId = paymentIntentId,
            PurchasedAt = DateTime.UtcNow
        });

        // Add credits to balance
        var balance = await _db.TenantCreditBalances
            .FirstOrDefaultAsync(b => b.TenantId == tenantId);

        if (balance is null)
        {
            balance = new TenantCreditBalance
            {
                TenantId = tenantId,
                UpdatedAt = DateTime.UtcNow
            };
            _db.TenantCreditBalances.Add(balance);
        }

        switch (provider)
        {
            case TranslationProvider.AzureTranslator:
                balance.AzureCredits += characterAmount;
                break;
            case TranslationProvider.GoogleCloudTranslate:
                balance.GoogleCredits += characterAmount;
                break;
            case TranslationProvider.DeepL:
                balance.DeepLCredits += characterAmount;
                break;
            default:
                balance.RemainingCredits += characterAmount;
                break;
        }

        balance.UpdatedAt = DateTime.UtcNow;

        // Audit log
        _db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenantId,
            Action = AuditAction.CreditPurchased,
            Details = $"Purchased {characterAmount:N0} {provider} credits for ${priceUsd:F2}.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        _logger.LogInformation("Tenant {TenantId} purchased {Amount} {Provider} credits.", tenantId, characterAmount, provider);
    }

    private async Task HandleSubscriptionUpdated(Event stripeEvent)
    {
        var subscription = stripeEvent.Data.Object as Stripe.Subscription;
        if (subscription is null) return;

        var dbSub = await _db.TenantSubscriptions
            .FirstOrDefaultAsync(s => s.StripeSubscriptionId == subscription.Id);

        if (dbSub is null)
        {
            _logger.LogWarning("Subscription {SubId} not found in database.", subscription.Id);
            return;
        }

        dbSub.Status = subscription.Status switch
        {
            "active" => SubscriptionStatus.Active,
            "past_due" => SubscriptionStatus.PastDue,
            "canceled" => SubscriptionStatus.Canceled,
            "trialing" => SubscriptionStatus.Trialing,
            "paused" => SubscriptionStatus.Paused,
            _ => SubscriptionStatus.Active
        };

        dbSub.CurrentPeriodStart = subscription.CurrentPeriodStart;
        dbSub.CurrentPeriodEnd = subscription.CurrentPeriodEnd;

        dbSub.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        _logger.LogInformation("Subscription {SubId} updated to status {Status}.", subscription.Id, dbSub.Status);
    }

    private async Task HandleSubscriptionDeleted(Event stripeEvent)
    {
        var subscription = stripeEvent.Data.Object as Stripe.Subscription;
        if (subscription is null) return;

        var dbSub = await _db.TenantSubscriptions
            .FirstOrDefaultAsync(s => s.StripeSubscriptionId == subscription.Id);

        if (dbSub is null) return;

        dbSub.Status = SubscriptionStatus.Canceled;
        dbSub.UpdatedAt = DateTime.UtcNow;

        // Downgrade plan state to Free
        var freePlan = await _db.Plans.FirstOrDefaultAsync(p => p.Tier == Orbita.Core.Enums.PlanTier.Free);
        if (freePlan is not null)
        {
            dbSub.PlanId = freePlan.Id;

            var planState = await _db.TenantPlanStates
                .FirstOrDefaultAsync(ps => ps.TenantId == dbSub.TenantId);

            if (planState is not null)
            {
                planState.PlanId = freePlan.Id;
                planState.CharactersUsedThisMonth = 0;
                planState.CharactersRemainingThisMonth = freePlan.MonthlyCharacterLimit;
            }
        }

        _db.AuditLogs.Add(new AuditLog
        {
            TenantId = dbSub.TenantId,
            Action = AuditAction.PlanChanged,
            Details = "Subscription canceled. Downgraded to Free plan.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        _logger.LogInformation("Subscription {SubId} canceled for tenant {TenantId}.", subscription.Id, dbSub.TenantId);
    }

    private async Task HandleInvoicePaymentFailed(Event stripeEvent)
    {
        var invoice = stripeEvent.Data.Object as Invoice;
        if (invoice is null) return;

        var dbSub = await _db.TenantSubscriptions
            .FirstOrDefaultAsync(s => s.StripeCustomerId == invoice.CustomerId);

        if (dbSub is null) return;

        dbSub.Status = SubscriptionStatus.PastDue;
        dbSub.UpdatedAt = DateTime.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            TenantId = dbSub.TenantId,
            Action = AuditAction.PlanChanged,
            Details = "Invoice payment failed. Subscription marked as past due.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        _logger.LogWarning("Invoice payment failed for tenant {TenantId}.", dbSub.TenantId);
    }
}
