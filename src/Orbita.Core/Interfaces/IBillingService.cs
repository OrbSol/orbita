using Orbita.Core.Enums;

namespace Orbita.Core.Interfaces;

public interface IBillingService
{
    Task<string> CreateCheckoutSessionAsync(int tenantId, int planId, string successUrl, string cancelUrl);
    Task<string> CreateCreditPackCheckoutAsync(int tenantId, TranslationProvider provider, long characterAmount, decimal priceUsd, string successUrl, string cancelUrl);
    Task<string> CreateCustomerPortalSessionAsync(int tenantId, string returnUrl);
    Task<string> GetOrCreateStripeCustomerAsync(int tenantId);
}
