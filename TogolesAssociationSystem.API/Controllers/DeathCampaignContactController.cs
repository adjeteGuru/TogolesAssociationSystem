using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TogoleseSolidarity.Application.Services;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/campaigns")]
[Authorize(Policy = "AdminPrivilege")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DeathCampaignContactController(
    IDeathCampaignContactService contactService,
    ILogger<DeathCampaignContactController> logger) : ControllerBase
{
    /// <summary>Returns the recorded next-of-kin contact for a death campaign.</summary>
    [HttpGet("{campaignId:guid}/next-of-kin")]
    [ProducesResponseType<DeathCampaignContactResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeathCampaignContactResponse>> Get(Guid campaignId, CancellationToken cancellationToken)
    {
        DeathCampaignContactResponse? contact = await contactService.GetAsync(campaignId, cancellationToken);
        return contact is null ? NotFound() : Ok(contact);
    }

    /// <summary>Deletes an inactive deceased member after the death campaign has closed.</summary>
    [HttpPost("{campaignId:guid}/delete-deceased-member")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteDeceasedMember(Guid campaignId, [FromBody] DeleteDeceasedMemberRequest request, CancellationToken cancellationToken)
    {
        if (!request.FamilyContactedAndFundsSettled || !request.ConfirmPermanentDeletion)
            return BadRequest("Confirm both family contact and settlement and permanent deletion.");

        string? subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(subject, out Guid actorId)) return Forbid();

        DeathMemberDeletionResult result = await contactService.DeleteMemberAsync(campaignId, actorId, cancellationToken);
        if (result == DeathMemberDeletionResult.Deleted)
        {
            logger.LogWarning("Administrator {ActorId} deleted the deceased member for campaign {CampaignId}.", actorId, campaignId);
            return NoContent();
        }

        return result switch
        {
            DeathMemberDeletionResult.Forbidden => Forbid(),
            DeathMemberDeletionResult.NotFound => NotFound(),
            DeathMemberDeletionResult.CampaignNotClosed => Conflict("All death campaigns for the member must be closed before deletion."),
            DeathMemberDeletionResult.MemberActive => Conflict("The member must be inactive before deletion."),
            _ => Problem("The deceased member could not be deleted.")
        };
    }
}

/// <summary>Confirms the administrator completed the required checks before deletion.</summary>
public sealed record DeleteDeceasedMemberRequest(bool FamilyContactedAndFundsSettled, bool ConfirmPermanentDeletion);
