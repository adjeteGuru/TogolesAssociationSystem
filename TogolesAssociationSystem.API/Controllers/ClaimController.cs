using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.API.Extensions;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/claims")]
public class ClaimController(
    IMemberService memberService,
    IClaimService claimService,
    ILogger<ClaimController> logger) : ControllerBase
{

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPost("create-claim")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> MakeAClaimAsync(ClaimToAdd claimToAdd)
    {
        try
        {
            if (claimToAdd.ClaimType != ClaimType.Disability)
                return BadRequest("Only disability claims can be created through this endpoint.");

            Member membertoFetch = claimToAdd.ConvertToDto();

            if (string.IsNullOrEmpty(membertoFetch.FirstName) || string.IsNullOrEmpty(membertoFetch.LastName))
            {
                logger.LogWarning("First name or last name is null or empty.");
                return BadRequest();
            }

            Member? member = await memberService.RetrieveMember(membertoFetch.FirstName, membertoFetch.LastName);
            if (member == null)
            {
                logger.LogWarning("Claim cannot proceed because member is not found.");
                return NotFound();
            }

            Claim claim = claimToAdd.ConvertToDto(member);

            await claimService.CreateClaimAsync(claim);

            return Ok(claim);
        }
        catch (LastAdministratorException ex)
        {
            return Conflict(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError("Something wrong happened. Error: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetClaimByIdAsync(Guid id)
    {
        try
        {
            Claim? claim = await claimService.GetClaimByIdAsync(id);
            if (claim == null)
            {
                logger.LogWarning("No claim found with ID: {ClaimId}", id);
                return NotFound();
            }

            return Ok(claim);
        }
        catch (Exception ex)
        {
            logger.LogError("Something wrong happened. Error: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet("all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllClaimsAsync()
    {
        try
        {
            IEnumerable<Claim?> claims = await claimService.GetClaimsAsync();
            if (claims == null || !claims.Any())
            {
                logger.LogWarning("No claims found");
                return NotFound();
            }

            return Ok(claims);
        }
        catch (Exception ex)
        {
            logger.LogError("Something wrong happened. Error: {Error}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}
