using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    IStripePaymentService paymentService) : ControllerBase
{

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

            var contributorName = $"{member.FirstName} {member.LastName}";

            // Set success and cancel URLs to Blazor client-side routes
            var successUrl = "https://localhost:7031/payment-result?status=success";
            var cancelUrl = "https://localhost:7031/payment-result?status=failure";

            var paymentSession = await paymentService.CreateCheckoutSession(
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

            logger.LogInformation($"Payment session with id: {paymentSession.Id} created successfully.");

            var membership = new MembershipContribution
            {
                ContributionName = membershipToAdd.ContributionName,
                MemberId = member.Id,
                Amount = membershipToAdd.Amount,
                Currency = membershipToAdd.Currency,
                DateOfContribution = membershipToAdd.DateOfContribution ?? DateTime.UtcNow
            };

            await memberService.CreateMembership(membership);

            logger.LogInformation($"Membership contribution is created successfully for member id: {member.Id}.");

            var membershipDto = new MembershipContributionReadDto
            {
                Id = membership.Id,
                MemberId = member.Id,
                ContributionName = membership.ContributionName,
                Amount = membership.Amount,
                Currency = membership.Currency,
                DateOfContribution = membership.DateOfContribution,
                PaymentUrl = paymentSession.Url
            };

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
}
