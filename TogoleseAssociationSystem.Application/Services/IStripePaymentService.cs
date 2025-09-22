using Stripe.Checkout;

namespace TogoleseSolidarity.Application.Services;

public interface IStripePaymentService
{
    //Task<PaymentIntent> CreatePaymentIntent(long amount, string currency);
    Task<(Session session, string secret)> CreateCheckoutSession(long amount, string currency, string contributorname, string successUrl, string failureUrl);
}