using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[Authorize]
[Route("api/memberships")]
public class MembershipController(
    IMemberService memberService,
    IMapper mapper,
    ILogger<MembershipController> logger,
    IStripePaymentService paymentService,
    IOptionsSnapshot<StripeSettings> options) : ControllerBase
{
    //private readonly IMemberService memberService = memberService;
    //private readonly IMapper mapper = mapper;
    //private readonly ILogger<MembershipController> logger = logger;
    //private readonly IStripePaymentService paymentService = paymentService;
    private readonly string _endpointSecret = options.Value.WebhookSecret;

    [HttpGet("{id}", Name = "GetMembershipById")]
    public async Task<IActionResult> GetMembershipById(Guid id)
    {
        logger.LogInformation($"Request received to get membership contribution with id: {id}");
        try
        {
            var membership = await memberService.GetMembershipByIdAsync(id);

            if (membership == null)
            {
                logger.LogInformation("No membership found");
                return NotFound();
            }

            var membershipDto = mapper.Map<MembershipContributionReadDto>(membership);

            logger.LogInformation($"Membership with id: {id} found.");

            return Ok(membershipDto);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateMembershipAsync([FromBody] MembershipContributionToAdd membershipToAdd)
    {
        logger.LogInformation("Request received to create a new membership contribution.");

        try
        {
            if (membershipToAdd == null ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberFirstName) ||
                string.IsNullOrWhiteSpace(membershipToAdd.MemberLastName) ||
                membershipToAdd.Amount == null ||
                string.IsNullOrWhiteSpace(membershipToAdd.ContributionName))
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

            var contributorName = $"{member.FirstName} {member.LastName} for {membershipToAdd.ContributionName} on {membershipToAdd.DateOfContribution}";

            // Create the membership contribution first to get the Id
            var membership = new MembershipContribution
            {
                ContributionName = membershipToAdd.ContributionName,
                MemberId = member.Id,
                Amount = membershipToAdd.Amount,
                Currency = membershipToAdd.Currency,
                DateOfContribution = membershipToAdd.DateOfContribution ?? DateTime.UtcNow,
                PaymentStatus = PaymentStatus.Pending
            };

            await memberService.CreateMembership(membership);

            logger.LogInformation($"Membership contribution is created successfully for member id: {member.Id}.");

            // Now append the contribution Id to the successUrl
            //var successUrl = $"https://localhost:7031/payment-success/?id={membership.Id}";
            var successUrl = $"https://localhost:7031/payment-success/{membership.Id}";
            //var successUrl = $"https://localhost:7031/payment-success?status=success&contribution={membership.Id}";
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

            logger.LogInformation($"Payment session with id: {paymentSession.Id} created successfully.");

            var membershipDto = new MembershipContributionReadDto
            {
                Id = membership.Id,
                MemberId = member.Id,
                ContributionName = membership.ContributionName,
                Amount = membership.Amount,
                Currency = membership.Currency,
                DateOfContribution = membership.DateOfContribution,
                PaymentUrl = paymentSession.Url,
                PaymentStatus = membership.PaymentStatus,
            };

            return CreatedAtAction("GetMembershipById", new { id = membership.Id }, membershipDto);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAllMembershipsAsync()
    {
        logger.LogInformation("Request received to get all membership contributions.");

        List<MembershipContributionReadDto> membershipsRead = [];
        try
        {
            var memberships = await memberService.GetContributionsAsync();

            if (!memberships.Any())
            {
                logger.LogInformation("No memberships found");
                return NotFound();
            }
            var membershipsDtos = mapper.Map<IEnumerable<MembershipContributionReadDto>>(memberships);
            membershipsRead = [.. membershipsDtos];

            logger.LogInformation($"{membershipsRead.Count} memberships found.");

            return Ok(membershipsRead);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpPost("create-webhook")]
    public async Task<IActionResult> Post([FromBody] MembershipContributionToUpdate contributionToUpdate)
    {
        logger.LogInformation("Request received for Stripe webhook event.");

        //if (!Request.Headers.ContainsKey("Stripe-Signature"))
        //{
        //    logger.LogError("Missing Stripe-Signature header.");
        //    return BadRequest();
        //}

        //var signatureHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();
        //var payload = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

        //if (string.IsNullOrEmpty(_endpointSecret))
        //{
        //    logger.LogError("Stripe endpoint secret is not configured.");
        //    return BadRequest();
        //}

        //Event stripeEvent;
        //try
        //{
        //    stripeEvent = EventUtility.ConstructEvent(payload, signatureHeader, _endpointSecret);
        //    logger.LogInformation("Stripe event type: {StripeEventType}", stripeEvent.Type);
        //}
        //catch (Exception ex)
        //{
        //    logger.LogError("Stripe webhook signature verification failed: {Message}", ex.Message);
        //    return BadRequest();
        //}

        //if (stripeEvent.Type.Equals("payment_intent.succeeded", StringComparison.OrdinalIgnoreCase))
        //{
        //    var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        //    if (paymentIntent?.Metadata != null && paymentIntent.Metadata.TryGetValue("contributionId", out var contributionId))
        //    {
        //        if (Guid.TryParse(contributionId, out var guid))
        //        {
        //            logger.LogInformation($"Marking contribution {guid} as paid.");
        //            await memberService.MarkContributionAsPaidAsync(guid);
        //            logger.LogInformation($"Contribution {guid} marked as paid.");
        //        }
        //        else
        //        {
        //            logger.LogWarning("Invalid contributionId in payment intent metadata.");
        //        }
        //    }
        //    else
        //    {
        //        logger.LogWarning("Payment intent or contributionId metadata missing.");
        //    }
        //}

        logger.LogInformation($"Processing contribution ID: {contributionToUpdate.Id} to complete the payment.");

        await memberService.MarkContributionAsPaidAsync(contributionToUpdate.Id);

        logger.LogInformation($"Contribution ID: {contributionToUpdate.Id} marked as paid.");

        var membership = await memberService.GetMembershipByIdAsync(contributionToUpdate.Id);
        if (membership == null)
        {
            logger.LogWarning("Membership not found after marking as paid.");
            return NotFound();
        }

        return Ok();
    }
}
