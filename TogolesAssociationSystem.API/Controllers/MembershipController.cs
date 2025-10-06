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
using TogoleseSolidarity.Infrastructure.Repositories;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[Authorize]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/memberships")]
public class MembershipController(
    IMemberService memberService,
    IMembershipService membershipService,
    ICampaignService purposeService,
    IMapper mapper,
    ILogger<MembershipController> logger,
    IStripePaymentService paymentService,
    IOptionsSnapshot<StripeSettings> options) : ControllerBase
{
    private readonly string _endpointSecret = options.Value.WebhookSecret;

    [HttpGet("{id}", Name = "GetMembershipById")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MembershipContribution>> GetMembershipById(Guid id)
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

           // var campaign = await purposeService.GetCampaignByIdAsync(membership.ContributionPurposeId);

            //var membershipDto = new MembershipContributionReadDto
            //{
            //    ContributionPurposeId = membership.ContributionPurposeId,
            //    ContributionPurposeName = campaign.PurposeName,
            //    Amount = membership.Amount,
            //    Currency = membership.Currency,
            //    DateOfContribution = membership.DateOfContribution,
            //    PaymentStatus = membership.PaymentStatus
            //};

            logger.LogInformation("Membership with id: {ID} found.", id);

            return Ok(membership);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpPost("create-membership")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MembershipContribution>> CreateMembershipAsync([FromBody] MembershipContributionToAdd membershipToAdd)
    {
        logger.LogInformation("Request received to create a new membership contribution.");

        try
        {
            if (membershipToAdd == null ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberFirstName) ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberLastName) ||
                membershipToAdd.Amount == null ||
                membershipToAdd.ContributionPurposeId == Guid.Empty)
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

            string campaignName = membershipToAdd.ContributionPurposeName;
            if (string.IsNullOrWhiteSpace(campaignName))
            {
                var purpose = await purposeService.GetCampaignByIdAsync(membershipToAdd.ContributionPurposeId);
                if (purpose == null)
                {
                    logger.LogWarning("No contribution purpose found with id: {CampaignId}", membershipToAdd.ContributionPurposeId);
                    return BadRequest();
                }
                campaignName = purpose.PurposeName;
            }

            var contributorName = $"{member.FirstName} {member.LastName} for {campaignName} on {membershipToAdd.DateOfContribution}";

            var membership = new MembershipContribution
            {
                ContributionPurposeId = membershipToAdd.ContributionPurposeId,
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

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<MembershipContribution>>> GetAllMembershipsAsync()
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
            //var membershipsDtos = mapper.Map<IEnumerable<MembershipContributionReadDto>>(memberships);

            logger.LogInformation("{MembershipCount} memberships found.", memberships.Count());

            return Ok(memberships);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpPost("create-webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Post([FromBody] MembershipContributionToUpdate contributionToUpdate)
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

    // Add this PATCH endpoint to your MemberController

    [HttpPatch("contribution-status")]
    public async Task<IActionResult> UpdateContributionStatus([FromBody] UpdateUnpaidMemberContributionStatusDto dto)
    {
        logger.LogInformation("Request received to update contribution status.");
        if (dto == null || dto.MembershipContributionId == Guid.Empty)
        {
            logger.LogWarning("Invalid data provided for updating contribution status.");
            return BadRequest();
        }
        var contribution = await membershipService.GetMembershipByIdAsync(dto.MembershipContributionId);
        if (contribution == null)
        {
            logger.LogWarning("No membership contribution found with the provided ID: {MembershipContributionId}", dto.MembershipContributionId);
            return NotFound();
        }
        contribution.PaymentStatus = dto.PaymentStatus;
        if (dto.Amount.HasValue)
        {
            contribution.Amount = dto.Amount.Value;
        }

        var member = await memberService.UpdateContributionStatusAsync(contribution);
        if (member == null)
        {
            logger.LogWarning("Failed to update contribution status for membership contribution ID: {MembershipContributionId}", dto.MembershipContributionId);
            return NotFound();
        }
        logger.LogInformation("Contribution status updated successfully for membership contribution ID: {MembershipContributionId}", dto.MembershipContributionId);
        return Ok(member);
    }
}
