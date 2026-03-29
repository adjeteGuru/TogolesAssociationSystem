using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class StripePaymentService : IStripePaymentService
{
    public StripePaymentService(IOptionsSnapshot<StripeSettings> options)
    {         
        StripeConfiguration.ApiKey = options.Value.SecretKey ?? throw new ArgumentNullException(nameof(options), "Stripe SecretKey must be provided."); ;
    }

    public async Task<Session> CreateCheckoutSession(
        long amount,
        string currency,
        string contributorname,
        string successUrl,
        string failureUrl)
    {
        var sessionOptions = new SessionCreateOptions
        {
            PaymentMethodTypes = ["card"],
            LineItems =
                    [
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
                    ],
            Mode = "payment",
            SuccessUrl = successUrl,
            CancelUrl = failureUrl,
        };

        var sessionService = new SessionService();
        var session = await sessionService.CreateAsync(sessionOptions);
        return session;
    }

    public Event ConstructWebhookEvent(string payload, string signatureHeader, string secret)
    {
        return EventUtility.ConstructEvent(payload, signatureHeader, secret);
    }
}
