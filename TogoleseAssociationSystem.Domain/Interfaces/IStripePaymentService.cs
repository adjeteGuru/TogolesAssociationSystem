using Stripe;
using Stripe.Checkout;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IStripePaymentService
{
    Task<Session> CreateCheckoutSession(long amount, string currency, string contributorname, string successUrl, string failureUrl);
    Event ConstructWebhookEvent(string payload, string signatureHeader, string secret);
}