using Stripe;
using Stripe.Checkout;

namespace TogoleseSolidarity.Domain.Interfaces;

// Stripe's SDK is server-side; keep it out of the shared domain/WASM dependency graph.
public interface IStripePaymentService
{
    Task<Session> CreateCheckoutSession(long amount, string currency, string contributorname, string successUrl, string failureUrl, Guid contributionId);
    Event ConstructWebhookEvent(string payload, string signatureHeader, string secret);
}