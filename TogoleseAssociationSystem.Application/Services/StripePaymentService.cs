using Microsoft.Extensions.Options;
using Stripe;
using TogoleseSolidarity.Application.Configurations;

namespace TogoleseSolidarity.Application.Services;

public class StripePaymentService : IStripePaymentService
{
    public StripePaymentService(IOptionsSnapshot<StripeSettings> options)
    {
        StripeConfiguration.ApiKey = options.Value.SecretKey ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<PaymentIntent> CreatePaymentIntent(long amount, string currency = "GBP")
    {
        var paymentIntentOptions = new PaymentIntentCreateOptions
        {
            Amount = amount,
            Currency = currency,
            PaymentMethodTypes = new List<string> { "card" }
        };
        var paymentIntentService = new PaymentIntentService();
        var paymentIntent = await paymentIntentService.CreateAsync(paymentIntentOptions);
        
        return paymentIntent;
    }
}
