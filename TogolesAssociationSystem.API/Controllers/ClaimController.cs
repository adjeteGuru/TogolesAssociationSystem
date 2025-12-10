using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.API.Extensions;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/claims")]
public class ClaimController(
    IMemberService memberService,
    IClaimService claimService,
    ILogger<ClaimController> logger) : ControllerBase
{

   // [Authorize(Policy = "AdminPrivilege")]
    [HttpPost("create-claim")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> MakeAClaimAsync(ClaimToAdd claimToAdd)
    {
        logger.LogInformation("Request received to create a new claim.");

        try
        {
            var membertoFetch = claimToAdd.ConvertToDto();

            if (string.IsNullOrEmpty(membertoFetch.FirstName) || string.IsNullOrEmpty(membertoFetch.LastName))
            {
                logger.LogWarning("First name or last name is null or empty.");
                return BadRequest("First name and last name are required.");
            }

            var member = await memberService.RetrieveMember(membertoFetch.FirstName, membertoFetch.LastName);
            if (member == null)
            {
                logger.LogInformation("Claim cannot proceed because member is not found.");
                return NotFound();
            }

            logger.LogInformation("Member with id {MemberId} found.", member.Id);

            var claim = claimToAdd.ConvertToDto(member);

            await claimService.CreateClaimAsync(claim);

            logger.LogInformation("Claim created successfully with id: {ClaimId}", claim.Id);

            return Ok(claim);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Something wrong happened. Error: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

   // [Authorize]
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetClaimByIdAsync(Guid id)
    {
        logger.LogInformation("Request received to get claim with id: {ClaimId}", id);
        try
        {
            var claim = await claimService.GetClaimByIdAsync(id);
            if (claim == null)
            {
                logger.LogInformation("No claim found");
                return NotFound();
            }

            logger.LogInformation("Claim with id: {ClaimId} found.", id);
            return Ok(claim);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Something wrong happened. Error: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

   // [Authorize]
    [HttpGet("all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllClaimsAsync()
    {
        logger.LogInformation("Request received to get all claims.");
        try
        {
            var claims = await claimService.GetClaimsAsync();
            if (claims == null || !claims.Any())
            {
                logger.LogInformation("No claim found");
                return NotFound();
            }
            logger.LogInformation("{Count} claims found.", claims.Count());
            return Ok(claims);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Something wrong happened. Error: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}
