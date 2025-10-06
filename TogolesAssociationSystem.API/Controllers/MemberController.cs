using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.JsonPatch;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/members")]
public class MemberController(
    IMemberService memberService,
    IMembershipService membershipService,
    ICampaignService contributionPurposeService,
    IClaimService claimService,
    IMapper mapper,
    ILogger<MemberController> logger) : ControllerBase
{
    private const int MaxPageSize = 50;
    private const int DefaultPageSize = 30;
    private const int DefaultPageNumber = 1;

    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<Member>>> GetAllMembersAsync(string? filter, int pageNumber, int pageSize)
    {
        logger.LogInformation("Request received to retrieve all members with filter: {Filter}", filter);

        //List<MemberRead> membersDto = [];
        IEnumerable<Member?> members = [];
        try
        {
            if (pageSize > MaxPageSize)
            {
                pageSize = MaxPageSize;
            }
            if (pageSize <= 0)
            {
                pageSize = DefaultPageSize;
            }
            if (pageNumber <= 0)
            {
                pageNumber = DefaultPageNumber;
            }

            if (!members.Any())
            {
                logger.LogInformation("No members found for filter: {Filter}", filter);
                return Ok(members);
            }

            members = await memberService.GetMembersAsync(filter, pageNumber, pageSize);

            var contributions = await membershipService.GetContributionsAsync();
            //var openedCampaigns = await contributionPurposeService.GetAllOpenedCampaignsAsync();
            var claims = await claimService.GetClaimsAsync();

            if (contributions.ToList().Count == 0 || claims.ToList().Count == 0)
            {
                //membersDto = members!.ConvertToDto();
                return Ok(members);
            }
            else
            {
                //var contributionsDto = contributions!.ConvertToDto(openedCampaigns);
                //var claimsReadDto = claims!.ConvertToDto();
                //membersDto = members!.ConvertToDto(contributionsDto, claimsReadDto);

                members = members.Select(member =>
                {
                    member.Memberships = contributions?.Where(c => c.MemberId == member.Id).ToList() ?? new List<MembershipContribution?>();
                    member.Claims = claims?.Where(c => c.MemberId == member.Id).ToList() ?? new List<Claim?>();
                    return member;
                }).ToList();
            }

            logger.LogInformation("Members total count: {Count} successfully found for filter: {Filter}", members.Count(), filter);

            return Ok(members);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving members. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpGet("all-members")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<Member>>> GetAll()
    {
        logger.LogInformation("Request received to retrieve all existing members");
        try
        {
            var members = await memberService.GetAllExistingMembersAsync();
            if (!members.Any())
            {
                logger.LogInformation("No members found in the system");
                return Ok(members);
            }
            logger.LogInformation("Members total count: {Count} successfully found", members.Count());

            return Ok(members);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving all members. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Member>> GetMemberById(Guid id)
    {
        logger.LogInformation("Request received to retrieve a member");

        try
        {
            var member = await memberService.GetMemberByIdAsync(id);
            if (member is null)
            {
                logger.LogInformation("No member found with ID: {Id}", id);
                return NotFound();
            }
            //var memberDto = mapper.Map<MemberRead>(member);
            logger.LogInformation("Member with ID: {Id} successfully found", id);
            return Ok(member);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving member by ID: {Id}. Error: {ErrorMessage}", id, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpPost("create-member")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Member>> CreateNewMemberAsync([FromBody] MemberToAdd memberToAdd)
    {
        logger.LogInformation("Request received to create a member");

        if (memberToAdd is null)
        {
            logger.LogWarning("Member to add is null.");
            return BadRequest();
        }
        try
        {
            var existingMemberId = await memberService.CheckExistMemberByDetailsAsync(
                memberToAdd.FirstName, memberToAdd.LastName, memberToAdd.Email);

            if (existingMemberId is not null && existingMemberId != Guid.Empty)
            {
                logger.LogInformation("Member already exists with ID: {Id}", existingMemberId);

                return Ok(new { Id = existingMemberId });
            }
            var member = mapper.Map<Member>(memberToAdd);
            await memberService.CreateMember(member);

            logger.LogInformation("New member created successfully with ID: {Id}", member.Id);
            return CreatedAtAction(nameof(GetMemberById), new { id = member.Id }, member);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error creating new member. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("name")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Member>> CheckExistMemberByName(string firstname, string lastname, string? email = null)
    {
        logger.LogInformation("Request received to lookup member by name");
        try
        {
            Guid? memberId = await memberService.CheckExistMemberByDetailsAsync(firstname, lastname, email);

            if (memberId is null || memberId == Guid.Empty)
            {
                logger.LogInformation("No member found with the provided details.");
                return NotFound();
            }

            logger.LogInformation("Member found with ID: {Id}", memberId);
            return Ok(memberId);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error checking member existence. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpPatch("{id}/update-member")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Member>> PatchMemberAsync(Guid id, [FromBody] JsonPatchDocument<MemberUpdateDto> patchDoc)
    {
        logger.LogInformation("Request received to patch a member");

        if (patchDoc == null)
        {
            logger.LogWarning("Patch document is null.");
            return BadRequest();
        }

        try
        {
            var existingMember = await memberService.GetMemberByIdAsync(id);
            if (existingMember is null)
            {
                logger.LogInformation("No member found with ID: {Id}", id);
                return NotFound();
            }

            var memberToPatch = mapper.Map<MemberUpdateDto>(existingMember);
            patchDoc.ApplyTo(memberToPatch);

            if (!ModelState.IsValid)
            {
                logger.LogWarning("Validation failed for patched member.");
                return BadRequest(ModelState);
            }

            mapper.Map(memberToPatch, existingMember);

            try
            {
                await memberService.UpdateMember(existingMember);
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogWarning("Concurrency conflict when patching member with ID: {Id}", id);
                return Conflict("The member was updated by another user. Please reload and try again.");
            }

            logger.LogInformation("Member with ID: {Id} patched successfully", id);
            return NoContent();
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error patching member by ID: {Id}. Error: {ErrorMessage}", id, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpPatch("update-status")]
    public async Task<ActionResult<Member>> UpdateContributionStatus(UpdateUnpaidMemberContributionStatusDto dto)
    {
        logger.LogInformation("Request received to update contribution status.");
        try
        {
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

            await memberService.UpdateContributionStatusAsync(contribution);
            //if (member == null)
            //{
            //    logger.LogWarning("Failed to update contribution status for membership contribution ID: {MembershipContributionId}", dto.MembershipContributionId);
            //    return NotFound();
            //}
            logger.LogInformation("Contribution status updated successfully for membership contribution ID: {MembershipContributionId}", dto.MembershipContributionId);
            return NoContent();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating contribution status.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}