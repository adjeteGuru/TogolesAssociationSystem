//using Asp.Versioning;
//using Microsoft.AspNetCore.Mvc;
//using Stripe;
//using Stripe.Checkout;
//using TogoleseSolidarity.Application.DTOs;

//namespace TogoleseSolidarity.API.Controllers;

//[ApiController]
//[Route("api/payments")]
////[ApiVersion(1)]
//public class PaymentController : ControllerBase
//{
//    private readonly IConfiguration configuration;

//    public PaymentController(IConfiguration configuration)
//    {
//        this.configuration = configuration;
//    }

//    [HttpPost("create-payment-intent")]
//    public async Task<IActionResult> CreatePaymentIntent([FromBody] MembershipContributionToAdd contributionToAdd)
//    {
//        var options = new PaymentIntentCreateOptions
//        {
//            Amount = contributionToAdd.Amount,
//            Currency = contributionToAdd.Currency,
//            PaymentMethodTypes = new List<string> { "card" }
//        };

//        var service = new PaymentIntentService();
//        var paymentIntent = service.Create(options);

//        return Ok(new { clientSecret = paymentIntent.ClientSecret });
//        //var options = new SessionCreateOptions
//        //{
//        //    PaymentMethodTypes = new List<string> { "card" },
//        //    LineItems = new List<SessionLineItemOptions>
//        //    {
//        //        new SessionLineItemOptions
//        //        {
//        //            PriceData = new SessionLineItemPriceDataOptions
//        //            {
//        //                UnitAmount = 2000, // Amount in cents (e.g., $20.00)
//        //                Currency = "usd",
//        //                ProductData = new SessionLineItemPriceDataProductDataOptions
//        //                {
//        //                    Name = "Sample Product",
//        //                },
//        //            },
//        //            Quantity = 1,
//        //        },
//        //    },
//        //    Mode = "payment",
//        //    SuccessUrl = "https://yourdomain.com/success",
//        //    CancelUrl = "https://yourdomain.com/cancel",
//        //};

//        //var service = new SessionService();
//        //Session session = service.Create(options);

//        //return Ok(new { sessionId = session.Id });
//    }

//    [HttpPost("webhook")]
//    public async Task<IActionResult> HandleWebhook()
//    {
//        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
//        try
//        {
//            var stripeEvent = EventUtility.ConstructEvent(
//                json,
//                Request.Headers["Stripe-Signature"],
//                "your_webhook_secret"
//            );

//            if (stripeEvent.Type == "checkout.session.completed")
//            {
//                var session = stripeEvent.Data.Object as Session;
//                // Handle successful payment
//            }

//            return Ok();
//        }
//        catch (StripeException e)
//        {
//            return BadRequest(e.Message);
//        }
//    }
//}
