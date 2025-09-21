using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.API.Extensions;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
//[Authorize]
[Route("api/[controller]")]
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

    [HttpPost]
    public async Task<IActionResult> CreateMembershipAsync([FromBody] MembershipContributionToAdd membershipToAdd)
    {
        try
        {
            var membertoFetch = membershipToAdd.ConvertToDto();

            var member = await memberService.RetrieveMember(membertoFetch.FirstName!, membertoFetch.LastName!);
            if (member == null)
            {
                logger.LogInformation("No member found");
                return NotFound();
            }
            var membership = membershipToAdd.ConvertToDto(member);

            //If your payment flow is asynchronous (e.g., requires user action), you may need to handle webhooks or polling for payment confirmation before creating the membership.
            var paymentIntent = await paymentService.CreatePaymentIntent(membershipToAdd.Amount, membershipToAdd.Currency);

            if (paymentIntent is null)
            {
                logger.LogWarning("Payment intent creation failed.");
                return BadRequest("Payment could not be processed.");
            }
            /// One of: <c>canceled</c>, <c>processing</c>, <c>requires_action</c>,
            /// <c>requires_capture</c>, <c>requires_confirmation</c>, <c>requires_payment_method</c>,
            /// or <c>succeeded</c>.

            //if (!string.Equals(paymentIntent.Status, "succeeded", StringComparison.OrdinalIgnoreCase))
            //{
            //    logger.LogWarning("Payment was not successful. Status: {Status}", paymentIntent.Status);
            //    return BadRequest($"Payment was not successful. Status: {paymentIntent.Status}");
            //}

            membership.ClientSecret = paymentIntent.ClientSecret;

            await memberService.CreateMembership(membership);

            return CreatedAtAction("GetMembershipById", new { id = membership.Id }, membership);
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
