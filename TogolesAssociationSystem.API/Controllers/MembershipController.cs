using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Stripe;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.DTOs;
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
    public async Task<ActionResult<Contribution>> CreateMembershipAsync([FromBody] ContributionToAdd membershipToAdd)
    {
        logger.LogInformation("Request received to create a new membership contribution.");

        try
        {
            if (membershipToAdd == null ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberFirstName) ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberLastName) ||
                membershipToAdd.Amount == null ||
                membershipToAdd.CampaignId == Guid.Empty)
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

            // var successUrl = $"https://localhost:7031/payment-success/{membership.Id}";
            //var cancelUrl = "https://localhost:7031/payment-failure?status=failure";
            var successUrl = $"https://red-water-08711f00f.6.azurestaticapps.net/payment-success/{membership.Id}";
            var cancelUrl = "https://red-water-08711f00f.6.azurestaticapps.net/payment-failure";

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

            logger.LogInformation("Payment session with id: {PaymentSessionId} created successfully.", paymentSession.Id);

            return CreatedAtAction(nameof(GetMembershipById), new { id = membership.Id }, membership);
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

    [AllowAnonymous]
    [HttpPost("create-webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Post([FromBody] ContributionToUpdate contributionToUpdate)
    {
        logger.LogInformation("Request received for Stripe webhook event.");

        if (!Request.Headers.ContainsKey("Stripe-Signature"))
        {
            logger.LogError("Missing Stripe-Signature header.");
            return BadRequest();
        }

        var signatureHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();
        var payload = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

        if (string.IsNullOrEmpty(_endpointSecret))
        {
            logger.LogError("Stripe endpoint secret is not configured.");
            return BadRequest();
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, signatureHeader, _endpointSecret);
            logger.LogInformation("Stripe event type: {StripeEventType}", stripeEvent.Type);
        }
        catch (Exception ex)
        {
            logger.LogError("Stripe webhook signature verification failed: {Message}", ex.Message);
            return BadRequest();
        }

        if (stripeEvent.Type.Equals("payment_intent.succeeded", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation($"Processing contribution ID: {contributionToUpdate.Id} to complete the payment.");

            await membershipService.MarkContributionAsPaidAsync(contributionToUpdate.Id);

            logger.LogInformation($"Contribution ID: {contributionToUpdate.Id} marked as paid.");
        }

        return Ok();
    }
}
