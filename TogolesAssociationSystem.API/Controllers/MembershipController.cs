using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.API.Extensions;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
//[Authorize]
[Route("api/memberships")]
public class MembershipController(
    IMemberService memberService,
    IMapper mapper,
    ILogger<MembershipController> logger,
    IStripePaymentService paymentService) : ControllerBase
{
    
    [HttpGet("{id}", Name = "GetMembershipById")]
    public async Task<IActionResult> GetMembershipById(Guid id)
    {
        try
        {
            var membership = await memberService.GetMembershipByIdAsync(id);

            if (membership == null)
            {
                logger.LogInformation("No membership found");
                return NotFound();
            }

            var membershipDto = mapper.Map<MembershipContributionReadDto>(membership);

            return Ok(membershipDto);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    // Pseudocode plan:
    // 1. Update CreateCheckoutSession in IStripePaymentService to accept success and cancel URLs.
    // 2. In CreateMembershipAsync, build absolute URLs for success and failure (cancel) endpoints.
    // 3. Pass these URLs to CreateCheckoutSession.
    // 4. Implement [HttpGet] endpoints for /api/memberships/payment-success and /api/memberships/payment-failure to handle Stripe redirects.

    [HttpPost]
    public async Task<IActionResult> CreateMembershipAsync([FromBody] MembershipContributionToAdd membershipToAdd)
    {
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

            var contributorName = $"{member.FirstName} {member.LastName}";

            // Build absolute URLs for success and cancel endpoints
            var request = HttpContext.Request;
            var baseUrl = $"{request.Scheme}://{request.Host}";
            var successUrl = $"{baseUrl}/api/memberships/payment-success";
            var cancelUrl = $"{baseUrl}/api/memberships/payment-failure";

            // Update your payment service to accept these URLs
            var (paymentSession, clientSecret) = await paymentService.CreateCheckoutSession(
                membershipToAdd.Amount,
                membershipToAdd.Currency,
                contributorName,
                successUrl,
                cancelUrl
            );

            if (paymentSession == null)
            {
                logger.LogWarning("Payment session creation failed.");
                return BadRequest("Payment could not be processed.");
            }

            var membership = new MembershipContribution
            {
                ContributionName = membershipToAdd.ContributionName,
                ClientSecret = clientSecret,
                MemberId = member.Id,
                Amount = membershipToAdd.Amount,
                Currency = membershipToAdd.Currency,
                DateOfContribution = membershipToAdd.DateOfContribution ?? DateTime.UtcNow
            };

            await memberService.CreateMembership(membership);

            var membershipDto = mapper.Map<MembershipContributionReadDto>(membership);
            membershipDto.ClientSecret = clientSecret;
            membershipDto.PaymentUrl = paymentSession.Url;

            return CreatedAtAction("GetMembershipById", new { id = membership.Id }, new
            {
                Membership = membershipDto,
                PaymentUrl = paymentSession.Url
            });
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    // Add endpoints for payment success and failure
    [HttpGet("payment-success")]
    public IActionResult PaymentSuccess()
    {
        // You can redirect to a Blazor page or return a message
        // For example, redirect to a Blazor route:
        return Redirect("/payment-success");
    }

    [HttpGet("payment-failure")]
    public IActionResult PaymentFailure()
    {
        // You can redirect to a Blazor page or return a message
        return Redirect("/payment-failure");
    }

    [HttpGet]
    public async Task<IActionResult> GetAllMembershipsAsync()
    {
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
            return Ok(membershipsRead);
        }
        catch (Exception ex)
        {
            logger.LogWarning($"Something wrong happened. Error: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}
