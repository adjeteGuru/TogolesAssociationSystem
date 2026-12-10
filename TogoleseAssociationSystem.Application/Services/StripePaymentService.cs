//using Microsoft.Extensions.Options;
//using Stripe;
//using Stripe.Checkout;
//using TogoleseSolidarity.Application.Configurations;
//using TogoleseSolidarity.Domain.Interfaces;

//namespace TogoleseSolidarity.Application.Services;

//public class StripePaymentService : IStripePaymentService
//{
//    public StripePaymentService(IOptionsSnapshot<StripeSettings> options)
//    {         
//        StripeConfiguration.ApiKey = options.Value.SecretKey ?? throw new ArgumentNullException(nameof(options), "Stripe SecretKey must be provided."); ;
//    }

//    public async Task<Session> CreateCheckoutSession(
//        long amount,
//        string currency,
//        string contributorname,
//        string successUrl,
//        string failureUrl,
//        Guid contributionId)
//    {
//        SessionCreateOptions sessionOptions = new SessionCreateOptions
//        {
//            PaymentMethodTypes = ["card"],
//            LineItems =
//                    [
//                        new SessionLineItemOptions
//                        {
//                            PriceData = new SessionLineItemPriceDataOptions
//                            {
//                                UnitAmount = amount * 100,
//                                Currency = currency,
//                                ProductData = new SessionLineItemPriceDataProductDataOptions
//                                {
//                                    Name = contributorname,
//                                },
//                            },
//                            Quantity = 1,
//                        },
//                    ],
//            Mode = "payment",
//            SuccessUrl = successUrl,
//            CancelUrl = failureUrl,
//            Metadata = new Dictionary<string, string>
//            {
//                { "contributionId", contributionId.ToString() }
//            }
//        };

//        SessionService sessionService = new SessionService();
//        Session session = await sessionService.CreateAsync(sessionOptions);
//        return session;
//    }

//    public Event ConstructWebhookEvent(string payload, string signatureHeader, string secret)
//    {
//        return EventUtility.ConstructEvent(
//            payload, 
//            signatureHeader, 
//            secret, 
//            throwOnApiVersionMismatch: false
//        );
//    }
//}
