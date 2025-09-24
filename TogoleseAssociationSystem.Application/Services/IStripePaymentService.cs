using Stripe.Checkout;

namespace TogoleseSolidarity.Application.Services;

public interface IStripePaymentService
{
    Task<Session> CreateCheckoutSession(long amount, string currency, string contributorname, string successUrl, string failureUrl);
}