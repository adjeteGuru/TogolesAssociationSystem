using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Stripe;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/memberships")]
public class MembershipController(
    IMemberService memberService,
    IMembershipService membershipService,
    ICampaignService purposeService,
    ILogger<MembershipController> logger,
    IStripePaymentService paymentService,
    IOptionsSnapshot<StripeSettings> options) : ControllerBase
{
    private readonly string _endpointSecret = options.Value.WebhookSecret;

    [Authorize]
    [HttpGet("{id}", Name = "GetMembershipById")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<Contribution>> GetMembershipById(Guid id)
    {
        logger.LogInformation("Request received to get membership contribution with id: {ID}", id);
        try
        {
            var membership = await membershipService.GetMembershipByIdAsync(id);

            if (membership == null)
            {
                logger.LogInformation("No membership found");
                return NotFound();
            }

            logger.LogInformation("Membership with id: {ID} found.", id);

            return Ok(membership);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpPost("create-membership")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ContributionReadDto>> CreateMembershipAsync([FromBody] ContributionToAdd membershipToAdd)
    {
        logger.LogInformation("Request received to create a new membership contribution.");

        try
        {
            // Validate required fields. Avoid null comparison on non-nullable numeric types.
            if (membershipToAdd == null ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberFirstName) ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberLastName) ||
                membershipToAdd.CampaignId == Guid.Empty ||
                membershipToAdd.Amount <= 0) // ensure positive amount
            {
                logger.LogWarning("Invalid membership contribution data provided.");
                return BadRequest("Invalid membership contribution data.");
            }

            var member = await memberService.RetrieveMember(membershipToAdd.MemberFirstName, membershipToAdd.MemberLastName);
            if (member == null)
            {
                logger.LogInformation("No member found");
                return NotFound("Member not found.");
            }

            logger.LogInformation($"Member with id {member.Id} found.");

            string campaignName = membershipToAdd.CampaignName;
            if (string.IsNullOrWhiteSpace(campaignName))
            {
                var purpose = await purposeService.GetCampaignByIdAsync(membershipToAdd.CampaignId);
                if (purpose == null)
                {
                    logger.LogWarning("No contribution purpose found with id: {CampaignId}", membershipToAdd.CampaignId);
                    return BadRequest();
                }
                campaignName = purpose.CampaignName;
            }

            var contributorName = $"{member.FirstName} {member.LastName} for {campaignName} on {membershipToAdd.DateOfContribution}";

            var membership = new Contribution
            {
                CampaignId = membershipToAdd.CampaignId,
                MemberId = member.Id,
                Amount = membershipToAdd.Amount,
                Currency = membershipToAdd.Currency,
                DateOfContribution = membershipToAdd.DateOfContribution ?? DateTime.UtcNow,
                PaymentStatus = membershipToAdd.PaymentStatus
            };

            await membershipService.CreateMembership(membership);

            logger.LogInformation("Membership contribution is created successfully for member id: {MemberId}.", member.Id);

            var successUrl = $"https://localhost:7031/payment-success/{membership.Id}";
            var cancelUrl = "https://localhost:7031/payment-failure?status=failure";
            //var successUrl = $"https://red-water-08711f00f.6.azurestaticapps.net/payment-success/{membership.Id}";
            //var cancelUrl = "https://red-water-08711f00f.6.azurestaticapps.net/payment-failure?status=failure";

            var paymentSession = await paymentService.CreateCheckoutSession(
                membershipToAdd.Amount,
                membershipToAdd.Currency ?? "GBP",
                contributorName,
                successUrl,
                cancelUrl
            );

            if (paymentSession == null)
            {
                logger.LogWarning("Payment session creation failed.");
                return BadRequest("Payment could not be processed.");
            }

            var membershipToReturn = new ContributionReadDto
            {
                Id = membership.Id,
                Amount = membership.Amount,
                DateOfContribution = membership.DateOfContribution,
                CampaignId = membership.CampaignId,
                PaymentStatus = membership.PaymentStatus,
                PaymentUrl = paymentSession.Url // provide the Stripe-hosted URL back to the client
            };

            logger.LogInformation("Payment session with id: {PaymentSessionId} created successfully. Url: {Url}", paymentSession.Id, paymentSession.Url);

            return CreatedAtAction(nameof(GetMembershipById), new { id = membershipToReturn.Id }, membershipToReturn);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }


    [Authorize]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<Contribution>>> GetAllMembershipsAsync()
    {
        logger.LogInformation("Request received to get all membership contributions.");

        try
        {
            var memberships = await membershipService.GetContributionsAsync();

            if (!memberships.Any())
            {
                logger.LogInformation("No memberships found");
                return NotFound();
            }

            logger.LogInformation("{MembershipCount} memberships found.", memberships.Count());

            return Ok(memberships);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpPost("{id}/cleanup-unpaid-memberships")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<int>> CleanupUnpaidMemberships(Guid id)
    {
        logger.LogInformation("Request received to cleanup unpaid memberships for member: {MemberId}", id);

        try
        {
            var removedCount = await membershipService.RemoveUnpaidMembershipsAsync(id);

            if (removedCount == 0)
            {
                logger.LogInformation("No unpaid memberships to remove for member: {MemberId}", id);
                return Ok(new { removedCount, message = "No unpaid memberships found" });
            }

            logger.LogInformation("Removed {Count} unpaid membership(s) for member: {MemberId}", removedCount, id);
            return Ok(new { removedCount, message = $"Successfully removed {removedCount} unpaid membership(s)" });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error cleaning up unpaid memberships for member: {MemberId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    //THIS IS FOR TESTING PURPOSES ONLY. DO NOT DELETE
    [AllowAnonymous]
    [HttpPost("create-webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Post(ContributionToUpdate contributionToUpdate)
    {
        logger.LogInformation("Request received for Stripe webhook event.");

        logger.LogInformation($"Processing contribution ID: {contributionToUpdate.Id} to complete the payment.");

        await membershipService.MarkContributionAsPaidAsync(contributionToUpdate.Id);

        logger.LogInformation($"Contribution ID: {contributionToUpdate.Id} marked as paid.");


        logger.LogInformation("Webhook processing completed.");
        return Ok();
    }


    //todo: DO NOT DELETE. This is needed for webhook testing
    //[AllowAnonymous]
    //[HttpPost("create-webhook")]
    //[ProducesResponseType(StatusCodes.Status200OK)]
    //[ProducesResponseType(StatusCodes.Status404NotFound)]
    //[ProducesResponseType(StatusCodes.Status401Unauthorized)]
    //[ProducesResponseType(StatusCodes.Status403Forbidden)]
    //[ProducesResponseType(StatusCodes.Status500InternalServerError)]
    //public async Task<IActionResult> Post(ContributionToUpdate contributionToUpdate)
    //{
    //    logger.LogInformation("Request received for Stripe webhook event.");

    //    if (!Request.Headers.ContainsKey("Stripe-Signature"))
    //    {
    //        logger.LogError("Missing Stripe-Signature header.");
    //        return BadRequest();
    //    }

    //    logger.LogInformation("Stripe-Signature header found.");

    //    var signatureHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();
    //    var payload = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

    //    if (string.IsNullOrEmpty(_endpointSecret))
    //    {
    //        logger.LogError("Stripe endpoint secret is not configured.");
    //        return BadRequest();
    //    }

    //    logger.LogInformation("Stripe endpoint secret is configured.");

    //    Event stripeEvent;
    //    try
    //    {
    //        stripeEvent = EventUtility.ConstructEvent(payload, signatureHeader, _endpointSecret);
    //        logger.LogInformation("Stripe event type: {StripeEventType}", stripeEvent.Type);
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError("Stripe webhook signature verification failed: {Message}", ex.Message);
    //        return BadRequest();
    //    }

    //    PaymentIntent? paymentIntent = null;
    //    if (stripeEvent.Data?.Object != null)
    //    {
    //        // Serialize the object back to JSON, then deserialize as PaymentIntent
    //        var objectJson = JsonConvert.SerializeObject(stripeEvent.Data.Object);
    //        paymentIntent = JsonConvert.DeserializeObject<PaymentIntent>(objectJson);

    //        logger.LogInformation("PaymentIntent ID: {PiId}, Amount: {Amount}, Currency: {Currency}", paymentIntent?.Id, paymentIntent?.Amount, paymentIntent?.Currency);
    //    }
    //    if (stripeEvent.Type.Equals("payment_intent.succeeded", StringComparison.OrdinalIgnoreCase))
    //    {

    //        logger.LogInformation($"Processing contribution ID: {contributionToUpdate.Id} to complete the payment.");

    //        await membershipService.MarkContributionAsPaidAsync(contributionToUpdate.Id);

    //        logger.LogInformation($"Contribution ID: {contributionToUpdate.Id} marked as paid.");

    //        //try
    //        //{
    //        //    // Expect a metadata key (for example "contributionId") to carry your domain contribution id.
    //        //    if (paymentIntent?.Metadata != null && paymentIntent.Metadata.TryGetValue("contributionId", out var contributionIdStr) &&
    //        //        Guid.TryParse(contributionIdStr, out var contributionId))
    //        //    {
    //        //        logger.LogInformation("Processing contribution ID: {ContributionId} to complete the payment.", contributionId);
    //        //        await membershipService.MarkContributionAsPaidAsync(contributionId);
    //        //        logger.LogInformation("Contribution ID: {ContributionId} marked as paid.", contributionId);
    //        //    }
    //        //    else
    //        //    {
    //        //        logger.LogWarning("PaymentIntent succeeded but no contributionId metadata was found. Received PaymentIntent id: {PiId}", paymentIntent?.Id);
    //        //    }
    //        //}
    //        //catch (Exception ex)
    //        //{
    //        //    logger.LogError(ex, "Error processing payment_intent.succeeded event.");
    //        //    return StatusCode(StatusCodes.Status500InternalServerError);
    //        //}
    //    }

    //    logger.LogInformation("Webhook processing completed.");
    //    return Ok();
    //}
    //

    ////older version
    //public async Task<IActionResult> Post([FromBody] ContributionToUpdate contributionToUpdate)
    //{
    //    logger.LogInformation("Request received for Stripe webhook event.");

    //    if (!Request.Headers.ContainsKey("Stripe-Signature"))
    //    {
    //        logger.LogError("Missing Stripe-Signature header.");
    //        return BadRequest();
    //    }

    //    var signatureHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();
    //    var payload = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

    //    if (string.IsNullOrEmpty(_endpointSecret))
    //    {
    //        logger.LogError("Stripe endpoint secret is not configured.");
    //        return BadRequest();
    //    }

    //    Event stripeEvent;
    //    try
    //    {
    //        stripeEvent = EventUtility.ConstructEvent(payload, signatureHeader, _endpointSecret);
    //        logger.LogInformation("Stripe event type: {StripeEventType}", stripeEvent.Type);
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError("Stripe webhook signature verification failed: {Message}", ex.Message);
    //        return BadRequest();
    //    }

    //    if (stripeEvent.Type.Equals("payment_intent.succeeded", StringComparison.OrdinalIgnoreCase))
    //    {
    //        logger.LogInformation($"Processing contribution ID: {contributionToUpdate.Id} to complete the payment.");

    //        await membershipService.MarkContributionAsPaidAsync(contributionToUpdate.Id);

    //        logger.LogInformation($"Contribution ID: {contributionToUpdate.Id} marked as paid.");
    //    }

    //    return Ok();
    //}
}
