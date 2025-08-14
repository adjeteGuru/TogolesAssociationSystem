using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.API.Extensions;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Domain.Models;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
public class MemberController(IMemberService memberService, IMapper mapper, ILogger<MemberController> logger) : ControllerBase
{

    //[Authorize]
    //[Authorize(Policy = "AdminPrivilege")]
    [HttpGet]
    public async Task<IActionResult> GetAllMembersAsync(string? filter = null)
    {
        logger.LogInformation("Request received to retrieve all members with filter: {Filter}", filter);

        List<MemberRead> membersDto = [];
        try
        {
            IEnumerable<MembershipContributionReadDto> contributionsDto;
            IEnumerable<ClaimReadDto> claimsReadDto;

            var members = await memberService.GetMembersAsync(filter);

            if (!members.Any())
            {
                logger.LogInformation("No members found for filter: {Filter}", filter);
                return Ok(membersDto);
            }

            var contributions = await memberService.GetContributionsAsync();
            var claims = await memberService.GetClaimsAsync();

            if (contributions.ToList().Count == 0 || claims.ToList().Count == 0)
            {
                membersDto = members.ConvertToDto();
            }
            else
            {
                contributionsDto = contributions.ToList().ConvertToDto();
                claimsReadDto = claims.ToList().ConvertToDto();
                membersDto = members.ConvertToDto(contributionsDto, claimsReadDto);
            }

            logger.LogInformation("Members total count: {Count} successfully found for filter: {Filter}", membersDto.Count, filter);

            return Ok(membersDto);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving members. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    //[Authorize]
    //[Authorize(Policy = "AdminPolicy")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetMemberById(Guid id)
    {
        logger.LogInformation("Request received to retrieve a member");
        try
        {
            var member = await memberService.GetMemberByIdAsync(id);

            if (member == null)
            {
                logger.LogInformation("No member found with ID: {Id}", id);
                return NotFound();
            }
            var memberDto = mapper.Map<MemberRead>(member);

            return Ok(memberDto);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving member by ID: {Id}. Error: {ErrorMessage}", id, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    //[Authorize(Policy = "AdminaPrivilege")]
    //[Authorize(Policy = "AdminPolicy")]
    [HttpPost]
    public async Task<IActionResult> CreateNewMemberAsync([FromBody] MemberToAdd memberToAdd)
    {
        logger.LogInformation("Request received to create a member");
        if (memberToAdd == null)
        {
            logger.LogWarning("MemberToAdd is null.");
            return BadRequest("Member data is required.");
        }

        try
        {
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

    //[Authorize]
    [HttpGet("name")]
    public async Task<IActionResult> CheckExistMemberByName(string firstname, string lastname, string? email = null)
    {
        logger.LogInformation("Request received to check a member");
        try
        {
            Guid? memberId = email is not null
                ? await memberService.CheckExistMemberByDetails(email.Trim('"'), firstname, lastname)
                : await memberService.CheckExistMember(firstname, lastname);

            if (memberId is null || memberId == Guid.Empty)
            {
                logger.LogInformation("No member found with name: {FirstName} {LastName} and email: {Email}", firstname, lastname, email);
                return NotFound();
            }
            return Ok(memberId);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Something wrong happened. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    //[Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateMemberAsync(Guid id, MemberUpdateDto memberUpdate)
    {
        logger.LogInformation("Request received to update a member");
        if (id != memberUpdate.Id)
        {
            logger.LogWarning("Mismatch between route ID: {RouteId} and member ID: {MemberId}", id, memberUpdate.Id);
            return BadRequest();
        }

        try
        {
            var member = mapper.Map<Member>(memberUpdate);
             memberService.UpdateMember(member);

            logger.LogInformation("Member with ID: {Id} updated successfully", id);
            return Ok(memberUpdate);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Something wrong happened while updating member with ID: {Id}. Error: {ErrorMessage}", id, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}