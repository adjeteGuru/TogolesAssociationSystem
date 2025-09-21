using Stripe;

namespace TogoleseSolidarity.Application.Services;

public interface IStripePaymentService
{
    Task<PaymentIntent> CreatePaymentIntent(long amount, string currency);
}