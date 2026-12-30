using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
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
    ILogger<MembershipController> logger
    //IStripePaymentService paymentService,
    //IOptionsSnapshot<StripeSettings> options,
    /*IWebHostEnvironment environment*/) : ControllerBase
{
    //private readonly string _endpointSecret = options.Value.WebhookSecret;
    //private readonly string _clientUrl = options.Value.ClientUrl;
    //private readonly bool _bypassSignatureValidation = options.Value.BypassSignatureValidation;

    [Authorize]
    [HttpGet("{id}", Name = "GetMembershipById")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<Contribution>> GetMembershipById(Guid id)
    {        
        try
        {
            Contribution? membership = await membershipService.GetMembershipByIdAsync(id);

            if (membership == null)
            {
                logger.LogWarning("No membership found with ID: {Id}", id);
                return NotFound();
            }

            if (membership.MemberId is null || !IsCurrentMemberOrAdmin(membership.MemberId.Value))
            {
                return Forbid();
            }

            return Ok(membership);
        }
        catch (Exception ex)
        {
            logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    //[Authorize]
    //[HttpPost("create-membership")]
    //[ProducesResponseType(StatusCodes.Status200OK)]
    //[ProducesResponseType(StatusCodes.Status404NotFound)]
    //[ProducesResponseType(StatusCodes.Status400BadRequest)]
    //[ProducesResponseType(StatusCodes.Status401Unauthorized)]
    //[ProducesResponseType(StatusCodes.Status403Forbidden)]
    //public async Task<ActionResult<ContributionReadDto>> CreateMembershipAsync([FromBody] ContributionToAdd membershipToAdd)
    //{
    //    logger.LogInformation("Request received to create a new membership contribution.");

    //    try
    //    {
    //        if (membershipToAdd == null ||
    //            string.IsNullOrWhiteSpace(membershipToAdd.MemberFirstName) ||
    //            string.IsNullOrWhiteSpace(membershipToAdd.MemberLastName) ||
    //            membershipToAdd.CampaignId == Guid.Empty ||
    //            membershipToAdd.Amount <= 0)
    //        {
    //            logger.LogWarning("Invalid membership contribution data provided.");
    //            return BadRequest();
    //        }

    //        Member? member = await memberService.RetrieveMember(membershipToAdd.MemberFirstName, membershipToAdd.MemberLastName);
    //        if (member == null)
    //        {
    //            logger.LogInformation("No member found");
    //            return NotFound();
    //        }

    //        string campaignName = membershipToAdd.CampaignName;
    //        if (string.IsNullOrWhiteSpace(campaignName))
    //        {
    //            Campaign purpose = await purposeService.GetCampaignByIdAsync(membershipToAdd.CampaignId);
    //            if (purpose == null)
    //            {
    //                logger.LogWarning("No contribution purpose found with id: {CampaignId}", membershipToAdd.CampaignId);
    //                return BadRequest();
    //            }
    //            campaignName = purpose.CampaignName;
    //        }

    //        string contributorName = $"{member.FirstName} {member.LastName} for {campaignName} on {membershipToAdd.DateOfContribution}";

    //        Contribution membership = new()
    //        {
    //            CampaignId = membershipToAdd.CampaignId,
    //            MemberId = member.Id,
    //            Amount = membershipToAdd.Amount,
    //            Currency = membershipToAdd.Currency,
    //            DateOfContribution = membershipToAdd.DateOfContribution ?? DateTime.UtcNow,
    //            PaymentStatus = membershipToAdd.PaymentStatus
    //        };

    //        await membershipService.CreateMembership(membership);

    //        // Use configured client URL or fallback to localhost for local development
    //        string baseUrl = string.IsNullOrWhiteSpace(_clientUrl) ? "https://localhost:7031" : _clientUrl;
    //        string successUrl = $"{baseUrl}/payment-success/{membership.Id}";
    //        string cancelUrl = $"{baseUrl}/payment-failure?status=failure";

    //        logger.LogInformation(successUrl);

    //        Session? paymentSession;
    //        try
    //        {
    //            paymentSession = await paymentService.CreateCheckoutSession(
    //                membershipToAdd.Amount,
    //                membershipToAdd.Currency ?? "GBP",
    //                contributorName,
    //                successUrl,
    //                cancelUrl,
    //                membership.Id  // Pass contribution ID for webhook tracking
    //            );
    //        }
    //        catch (Exception stripeEx)
    //        {
    //            logger.LogError(stripeEx, "Stripe checkout session creation failed for membership {MembershipId}. URLs: Success={SuccessUrl}, Cancel={CancelUrl}",
    //                membership.Id, successUrl, cancelUrl);
    //            return StatusCode(StatusCodes.Status500InternalServerError, "Payment session could not be created. Please try again.");
    //        }

    //        if (paymentSession == null)
    //        {
    //            logger.LogWarning("Payment session creation returned null for membership {MembershipId}.", membership.Id);
    //            return BadRequest();
    //        }

    //        ContributionReadDto membershipToReturn = new()
    //        {
    //            Id = membership.Id,
    //            Amount = membership.Amount,
    //            DateOfContribution = membership.DateOfContribution,
    //            CampaignId = membership.CampaignId,
    //            PaymentStatus = membership.PaymentStatus,
    //            PaymentUrl = paymentSession.Url // provide the Stripe-hosted URL back to the client
    //        };

    //        return CreatedAtAction(nameof(GetMembershipById), new { id = membershipToReturn.Id }, membershipToReturn);
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError(ex, "Error creating membership contribution. Member: {FirstName} {LastName}, Campaign: {CampaignId}, Amount: {Amount}",
    //            membershipToAdd?.MemberFirstName, membershipToAdd?.MemberLastName, membershipToAdd?.CampaignId, membershipToAdd?.Amount);
    //        return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
    //    }
    //}


    [Authorize(Policy = "AdminPrivilege")]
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
            IEnumerable<Contribution?> memberships = await membershipService.GetContributionsAsync();

            if (!memberships.Any())
            {
                logger.LogInformation("No memberships found");
                return NotFound();
            }

            return Ok(memberships);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPost("{id}/cleanup-unpaid-memberships")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<int>> CleanupUnpaidMemberships(Guid id)
    {
        try
        {
            int removedCount = await membershipService.RemoveUnpaidMembershipsAsync(id);

            if (removedCount == 0)
            {
                return Ok(new { removedCount, message = "No unpaid memberships found" });
            }

            return Ok(new { removedCount, message = $"Successfully removed {removedCount} unpaid membership(s)" });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error cleaning up unpaid memberships for member: {MemberId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    private bool IsCurrentMemberOrAdmin(Guid memberId)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        string? isAdminClaim = User.Claims.FirstOrDefault(c =>
            string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
        if (bool.TryParse(isAdminClaim, out bool isAdmin) && isAdmin)
        {
            return true;
        }

        string? idClaim = User.Claims.FirstOrDefault(c =>
            c.Type == "sub" || c.Type == ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(idClaim, out Guid currentMemberId) && currentMemberId == memberId;
    }

    //THIS IS FOR TESTING PURPOSES ONLY. DO NOT DELETE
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

    //    logger.LogInformation($"Processing contribution ID: {contributionToUpdate.Id} to complete the payment.");

    //    await membershipService.MarkContributionAsPaidAsync(contributionToUpdate.Id);

    //    logger.LogInformation($"Contribution ID: {contributionToUpdate.Id} marked as paid.");


    //    logger.LogInformation("Webhook processing completed.");
    //    return Ok();
    //}


    // Manual payment confirmation endpoint (for testing/admin)
    //[Authorize]
    //[HttpPost("confirm-payment")]
    //[ProducesResponseType(StatusCodes.Status200OK)]
    //[ProducesResponseType(StatusCodes.Status400BadRequest)]
    //[ProducesResponseType(StatusCodes.Status404NotFound)]
    //[ProducesResponseType(StatusCodes.Status500InternalServerError)]
    //public async Task<IActionResult> ConfirmPayment([FromBody] ContributionToUpdate contributionToUpdate)
    //{
    //    logger.LogInformation("Manual payment confirmation requested for contribution: {ContributionId}", contributionToUpdate.Id);

    //    try
    //    {
    //        if (contributionToUpdate.Id == Guid.Empty)
    //        {
    //            logger.LogWarning("Invalid contribution ID provided for manual confirmation.");
    //            return BadRequest();
    //        }

    //        await membershipService.MarkContributionAsPaidAsync(contributionToUpdate.Id);

    //        logger.LogInformation("Contribution {ContributionId} manually marked as paid.", contributionToUpdate.Id);
    //        return Ok(new { message = "Payment confirmed successfully." });
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError(ex, "Error manually confirming payment for contribution: {ContributionId}", contributionToUpdate.Id);
    //        return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while confirming payment.");
    //    }
    //}

    // Stripe webhook endpoint (called by Stripe servers)
    //[AllowAnonymous]
    //[HttpPost("stripe-webhook")]
    //[ProducesResponseType(StatusCodes.Status200OK)]
    //[ProducesResponseType(StatusCodes.Status400BadRequest)]
    //[ProducesResponseType(StatusCodes.Status500InternalServerError)]
    //public async Task<IActionResult> StripeWebhook()
    //{
    //    logger.LogInformation("Stripe webhook event received.");

    //    // 1. Get Stripe signature header
    //    if (!Request.Headers.TryGetValue("Stripe-Signature", out StringValues value))
    //    {
    //        logger.LogError("Missing Stripe-Signature header.");
    //        return BadRequest();
    //    }

    //    string? signatureHeader = value.FirstOrDefault();
    //    if (string.IsNullOrEmpty(signatureHeader))
    //    {
    //        logger.LogError("Stripe-Signature header value is empty.");
    //        return BadRequest();
    //    }

    //    // 2. Read raw body
    //    string payload;
    //    using (StreamReader reader = new(HttpContext.Request.Body))
    //    {
    //        payload = await reader.ReadToEndAsync();
    //    }

    //    if (string.IsNullOrEmpty(payload))
    //    {
    //        logger.LogError("Request body is empty.");
    //        return BadRequest();
    //    }

    //    logger.LogInformation("Received webhook payload with length: {Length}", payload.Length);

    //    // 3. Verify webhook secret is configured
    //    if (string.IsNullOrEmpty(_endpointSecret))
    //    {
    //        logger.LogError("Stripe endpoint secret is not configured.");
    //        return StatusCode(StatusCodes.Status500InternalServerError, "Webhook secret not configured.");
    //    }

    //    // 4. Verify signature and construct event
    //    Event stripeEvent;

    //    // Development bypass for local testing (e.g., with Postman)
    //    if (_bypassSignatureValidation && environment.IsDevelopment())
    //    {
    //        logger.LogWarning("⚠️ DEVELOPMENT MODE: Bypassing Stripe signature validation. This should NEVER happen in production!");

    //        try
    //        {
    //            stripeEvent = EventUtility.ParseEvent(payload, throwOnApiVersionMismatch: false);  // ← Add parameter
    //            logger.LogInformation(stripeEvent.Type, stripeEvent.Id);
    //        }
    //        catch (Exception ex)
    //        {
    //            logger.LogError(ex, "Failed to parse webhook payload in bypass mode.");
    //            return BadRequest();
    //        }
    //    }
    //    else
    //    {
    //        try
    //        {
    //            stripeEvent = paymentService.ConstructWebhookEvent(payload, signatureHeader, _endpointSecret);
    //            logger.LogInformation(stripeEvent.Type, stripeEvent.Id);
    //        }
    //        catch (StripeException stripeEx)
    //        {
    //            logger.LogError(stripeEx, "Stripe webhook signature verification failed. Signature: {SignatureHeader}", 
    //                signatureHeader?.Substring(0, Math.Min(50, signatureHeader?.Length ?? 0)));
    //            return BadRequest();
    //        }
    //        catch (Exception ex)
    //        {
    //            logger.LogError(ex, "Error verifying webhook signature.");
    //            return StatusCode(StatusCodes.Status500InternalServerError);
    //        }
    //    }

    //    // 5. Process event based on type
    //    try
    //    {
    //        if (stripeEvent.Type == EventTypes.CheckoutSessionCompleted)
    //        {
    //            logger.LogInformation("Processing checkout.session.completed event.");

    //            Session? session = stripeEvent.Data.Object as Session;
    //            if (session != null && session.Metadata != null && 
    //                session.Metadata.TryGetValue("contributionId", out string? contributionIdStr) &&
    //                Guid.TryParse(contributionIdStr, out Guid contributionId))
    //            {
    //                logger.LogInformation("Marking contribution {ContributionId} as paid from checkout session {SessionId}.", 
    //                    contributionId, session.Id);

    //                await membershipService.MarkContributionAsPaidAsync(contributionId);

    //                logger.LogInformation("Contribution {ContributionId} marked as paid successfully.", contributionId);
    //            }
    //            else
    //            {
    //                logger.LogWarning(session?.Id);
    //            }
    //        }
    //        else if (stripeEvent.Type == EventTypes.PaymentIntentSucceeded)
    //        {
    //            logger.LogInformation("Processing payment_intent.succeeded event.");

    //            PaymentIntent? paymentIntent = stripeEvent.Data.Object as PaymentIntent;
    //            if (paymentIntent != null && paymentIntent.Metadata != null &&
    //                paymentIntent.Metadata.TryGetValue("contributionId", out string? contributionIdStr) &&
    //                Guid.TryParse(contributionIdStr, out Guid contributionId))
    //            {
    //                logger.LogInformation("Marking contribution {ContributionId} as paid from payment intent {PaymentIntentId}.", 
    //                    contributionId, paymentIntent.Id);

    //                await membershipService.MarkContributionAsPaidAsync(contributionId);

    //                logger.LogInformation("Contribution {ContributionId} marked as paid successfully.", contributionId);
    //            }
    //            else
    //            {
    //                logger.LogWarning(paymentIntent?.Id);
    //            }
    //        }
    //        else
    //        {
    //            logger.LogInformation(stripeEvent.Type);
    //        }

    //        logger.LogInformation("Webhook processing completed successfully.");
    //        return Ok();
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError(ex, "Error processing Stripe webhook event type: {EventType}", stripeEvent.Type);
    //        return StatusCode(StatusCodes.Status500InternalServerError);
    //    }
    //}
}
