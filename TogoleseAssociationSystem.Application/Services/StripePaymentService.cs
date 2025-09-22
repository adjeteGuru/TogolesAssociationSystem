using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using TogoleseSolidarity.Application.Configurations;

namespace TogoleseSolidarity.Application.Services;

public class StripePaymentService : IStripePaymentService
{
    private readonly string _secretKey;

    public StripePaymentService(IOptionsSnapshot<StripeSettings> options)
    {
        if (options?.Value?.SecretKey == null)
            throw new ArgumentNullException(nameof(options), "Stripe SecretKey must be provided.");

        _secretKey = options.Value.SecretKey;
        StripeConfiguration.ApiKey = _secretKey;
    }

    public async Task<(Session session, string secret)> CreateCheckoutSession(
        long amount,
        string currency,
        string contributorname,
        string successUrl,
        string failureUrl)
    {
        var sessionOptions = new SessionCreateOptions
        {
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = new List<SessionLineItemOptions>
                    {
                        new SessionLineItemOptions
                        {
                            PriceData = new SessionLineItemPriceDataOptions
                            {
                                UnitAmount = amount * 100,
                                Currency = currency,
                                ProductData = new SessionLineItemPriceDataProductDataOptions
                                {
                                    Name = contributorname,
                                },
                            },
                            Quantity = 1,
                        },
                    },
            Mode = "payment",
            SuccessUrl = successUrl,
            CancelUrl = failureUrl,
        };

        var sessionService = new SessionService();
        var session = await sessionService.CreateAsync(sessionOptions);
        return (session, _secretKey);
    }
}
