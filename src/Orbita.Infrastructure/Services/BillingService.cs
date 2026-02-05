using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Orbita.Core.Entities;
using Orbita.Core.Enums;
using Orbita.Core.Interfaces;
using Orbita.Infrastructure.Data;
using Stripe;

namespace Orbita.Infrastructure.Services;

public class BillingService : IBillingService
{
    private readonly OrbitaDbContext _db;
    private readonly ILogger<BillingService> _logger;

    public BillingService(OrbitaDbContext db, ILogger<BillingService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<string> GetOrCreateStripeCustomerAsync(int tenantId)
    {
        var subscription = await _db.TenantSubscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId);

        if (subscription is not null && !string.IsNullOrEmpty(subscription.StripeCustomerId))
            return subscription.StripeCustomerId;

        var tenant = await _db.Tenants.FindAsync(tenantId)
            ?? throw new InvalidOperationException($"Tenant {tenantId} not found.");

        var customerService = new CustomerService();
        var customer = await customerService.CreateAsync(new CustomerCreateOptions
        {
            Name = tenant.GuildName,
            Metadata = new Dictionary<string, string>
            {
                ["tenantId"] = tenantId.ToString(),
                ["guildId"] = tenant.DiscordGuildId.ToString()
            }
        });

        if (subscription is null)
        {
            subscription = new TenantSubscription
            {
                TenantId = tenantId,
                PlanId = 1, // Free
                StripeCustomerId = customer.Id,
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
            subscription.StripeCustomerId = customer.Id;
            subscription.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return customer.Id;
    }

    public async Task<string> CreateCheckoutSessionAsync(int tenantId, int planId, string successUrl, string cancelUrl)
    {
        var plan = await _db.Plans.FindAsync(planId)
            ?? throw new InvalidOperationException($"Plan {planId} not found.");

        if (string.IsNullOrEmpty(plan.StripePriceId))
            throw new InvalidOperationException($"Plan '{plan.Name}' does not have a Stripe Price ID configured.");

        var customerId = await GetOrCreateStripeCustomerAsync(tenantId);

        var sessionService = new Stripe.Checkout.SessionService();
        var session = await sessionService.CreateAsync(new Stripe.Checkout.SessionCreateOptions
        {
            Customer = customerId,
            Mode = "subscription",
            LineItems =
            [
                new Stripe.Checkout.SessionLineItemOptions
                {
                    Price = plan.StripePriceId,
                    Quantity = 1
                }
            ],
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Metadata = new Dictionary<string, string>
            {
                ["tenantId"] = tenantId.ToString(),
                ["planId"] = planId.ToString()
            },
            SubscriptionData = new Stripe.Checkout.SessionSubscriptionDataOptions
            {
                Metadata = new Dictionary<string, string>
                {
                    ["tenantId"] = tenantId.ToString(),
                    ["planId"] = planId.ToString()
                }
            }
        });

        return session.Url;
    }

    public async Task<string> CreateCreditPackCheckoutAsync(
        int tenantId,
        TranslationProvider provider,
        long characterAmount,
        decimal priceUsd,
        string successUrl,
        string cancelUrl)
    {
        var customerId = await GetOrCreateStripeCustomerAsync(tenantId);

        var sessionService = new Stripe.Checkout.SessionService();
        var session = await sessionService.CreateAsync(new Stripe.Checkout.SessionCreateOptions
        {
            Customer = customerId,
            Mode = "payment",
            LineItems =
            [
                new Stripe.Checkout.SessionLineItemOptions
                {
                    PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                    {
                        Currency = "usd",
                        UnitAmount = (long)(priceUsd * 100),
                        ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"Orbita Credit Pack — {provider} {characterAmount:N0} characters"
                        }
                    },
                    Quantity = 1
                }
            ],
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            Metadata = new Dictionary<string, string>
            {
                ["tenantId"] = tenantId.ToString(),
                ["provider"] = provider.ToString(),
                ["characterAmount"] = characterAmount.ToString(),
                ["priceUsd"] = priceUsd.ToString("F2")
            }
        });

        return session.Url;
    }

    public async Task<string> CreateCustomerPortalSessionAsync(int tenantId, string returnUrl)
    {
        var customerId = await GetOrCreateStripeCustomerAsync(tenantId);

        var sessionService = new Stripe.BillingPortal.SessionService();
        var session = await sessionService.CreateAsync(new Stripe.BillingPortal.SessionCreateOptions
        {
            Customer = customerId,
            ReturnUrl = returnUrl
        });

        return session.Url;
    }
}
