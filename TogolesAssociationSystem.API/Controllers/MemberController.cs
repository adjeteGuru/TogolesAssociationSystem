using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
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
    IClaimService claimService,
    ICampaignService purposeService,
    IMapper mapper,
    ILogger<MemberController> logger) : ControllerBase
{
    private const int MaxPageSize = 20;
    private const int DefaultPageSize = 20;
    private const int DefaultPageNumber = 1;

    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<Member>>> GetAllMembersAsync(
        [FromQuery] string? filter,
        [FromQuery(Name = "currentPage")] int pageNumber = DefaultPageNumber,
        [FromQuery(Name = "itemsPerPage")] int pageSize = DefaultPageSize)
    {
        logger.LogInformation("Request received to retrieve all members with filter: {Filter} (page {Page}, size {Size})", filter, pageNumber, pageSize);

        try
        {
            if (pageSize > MaxPageSize) pageSize = MaxPageSize;
            if (pageSize <= 0) pageSize = DefaultPageSize;
            if (pageNumber <= 0) pageNumber = DefaultPageNumber;

            // Quick auth debug logging (safe for development only)
            logger.LogDebug("User authenticated: {Authenticated}. Claims: {Claims}", User?.Identity?.IsAuthenticated, User?.Claims?.Select(c => c.Type + ":" + c.Value));

            List<Member?> members = (await memberService.GetMembersAsync(filter, pageNumber, pageSize)).ToList();

            if (members.Count == 0)
            {
                logger.LogInformation("No members found for filter: {Filter}", filter);
                return Ok(members);
            }

            var contributions = await membershipService.GetContributionsAsync();
            var claims = await claimService.GetClaimsAsync();

            int totalCount = await memberService.CountMembersAsync(filter);
            Response.Headers["X-Total-Count"] = totalCount.ToString();

            if (!contributions.Any() || !claims.Any())
            {
                return Ok(members);
            }

            members = members.Select(member =>
            {
                member!.Memberships = [.. contributions.Where(c => c != null && c.MemberId == member.Id)];
                member.Claims = [.. claims.Where(c => c != null && c.MemberId == member.Id)];
                return member;
            }).ToList()!;

            logger.LogInformation("Members total count: {Count} successfully found for filter: {Filter}", totalCount, filter);
            return Ok(members);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving members. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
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
    [ResponseCache(CacheProfileName = "Default30")] // Cache for 30 seconds
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Member>> GetMemberById(
        Guid id,
        [FromQuery] bool excludeZeroAmounts = false,
        [FromQuery] bool includeTotals = true,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        logger.LogInformation("Request received to retrieve a member with ID: {Id}, excludeZeroAmounts: {ExcludeZero}, includeTotals: {IncludeTotals}, page: {Page}, pageSize: {PageSize}", 
            id, excludeZeroAmounts, includeTotals, pageNumber, pageSize);

        try
        {
            var member = await memberService.GetMemberByIdAsync(id);
            if (member is null)
            {
                logger.LogInformation("No member found with ID: {Id}", id);
                return NotFound();
            }

            // Filter out zero amount contributions if requested
            if (excludeZeroAmounts && member.Memberships != null)
            {
                member.Memberships = [.. member.Memberships.Where(m => m != null && m.Amount != 0)];
            }

            // Store total count BEFORE pagination
            var totalContributions = member.Memberships?.Count ?? 0;

            // Calculate total contributions amount if requested (before pagination)
            if (includeTotals && member.Memberships != null)
            {
                member.TotalContributions = member.Memberships
                    .Where(m => m != null)
                    .Sum(m => m!.Amount);
            }

            // Apply pagination to memberships
            if (member.Memberships != null && totalContributions > 0)
            {
                // Ensure page number is valid
                pageNumber = Math.Max(1, pageNumber);
                pageSize = Math.Max(1, Math.Min(100, pageSize)); // Limit max page size to 100

                var totalPages = (int)Math.Ceiling((double)totalContributions / pageSize);

                member.Memberships = member.Memberships
                    .OrderByDescending(m => m?.DateOfContribution ?? DateTime.MinValue)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // Add pagination metadata to response headers
                Response.Headers["X-Total-Count"] = totalContributions.ToString();
                Response.Headers["X-Page-Number"] = pageNumber.ToString();
                Response.Headers["X-Page-Size"] = pageSize.ToString();
                Response.Headers["X-Total-Pages"] = totalPages.ToString();

                logger.LogInformation("Pagination applied: Page {Page} of {TotalPages}, showing {Count} of {Total} contributions", 
                    pageNumber, totalPages, member.Memberships.Count, totalContributions);
            }

            logger.LogInformation("Member with ID: {Id} successfully found with {DisplayedCount} memberships (of {TotalCount} total) and total contributions: {Total}", 
                id, member.Memberships?.Count ?? 0, totalContributions, member.TotalContributions);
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
                // Update the existing member instead of creating a duplicate
                var existingMember = await memberService.GetMemberByIdAsync(existingMemberId.Value);
                if (existingMember != null)
                {
                    mapper.Map(memberToAdd, existingMember);
                    await memberService.UpdateMember(existingMember);

                    logger.LogInformation("Existing member updated successfully with ID: {Id}", existingMember.Id);
                    return Ok(existingMember);
                }
                // If lookup failed unexpectedly, fall through to create new
                logger.LogWarning("Member existence reported but member fetch returned null for ID: {Id}", existingMemberId);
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
    public async Task<ActionResult> PatchMemberAsync(Guid id, [FromBody] MemberUpdateDto memberUpdateDto)
    {
        logger.LogInformation("Request received to patch a member");

        if (memberUpdateDto == null || memberUpdateDto.Id != id)
        {
            logger.LogWarning("Invalid patch data provided.");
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

            mapper.Map(memberUpdateDto, existingMember);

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

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPatch("update-status")]
    public async Task<ActionResult<Member>> UpdateContributionStatus(UpdateUnpaidMemberContributionStatusDto dto)
    {
        logger.LogInformation("Request received to update contribution status.");
        try
        {
            if (dto == null || dto.ContributionId == Guid.Empty)
            {
                logger.LogWarning("Invalid data provided for updating contribution status.");
                return BadRequest();
            }

            var contribution = await membershipService.GetMembershipByIdAsync(dto.ContributionId);
            if (contribution == null)
            {
                logger.LogWarning("No membership contribution found with the provided ID: {MembershipContributionId}", dto.ContributionId);

               logger.LogInformation("Creating a new membership contribution as it does not exist.");
                
                contribution = new Contribution
                {
                    Id = dto.ContributionId,
                    MemberId = dto.MemberId,
                    Amount = dto.Amount ?? 0,
                    Currency = dto.Currency,
                    DateOfContribution = dto.DateOfContribution,
                    PaymentStatus = dto.PaymentStatus,
                    CampaignId = dto.CampaignId
                };
                await membershipService.CreateMembership(contribution);

                logger.LogInformation("New membership contribution created with ID: {MembershipContributionId}", contribution.Id);
            }
 
           // await memberService.UpdateContributionStatusAsync(contribution);
           //var member = await memberService.GetMemberByIdAsync(dto.MemberId);
            logger.LogInformation("Contribution status updated successfully for membership contribution ID: {MembershipContributionId}", dto.ContributionId);
            return NoContent();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating contribution status.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("email")]
    public async Task<ActionResult<Member>> GetMemberByEmail(string email)
    {
        logger.LogInformation("Request received to retrieve a member by email.");
        if (string.IsNullOrWhiteSpace(email))
        {
            logger.LogWarning("Email parameter is null or empty.");
            return BadRequest("Email parameter is required.");
        }
        try
        {
            var member = await memberService.GetMemberByEmail(email);
            if (member is null)
            {
                logger.LogInformation("No member found with email: {Email}", email);
                return NotFound();
            }
            logger.LogInformation("Member with email: {Email} successfully found", email);
            return Ok(member);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving member by email: {Email}. Error: {ErrorMessage}", email, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("campaigns/{campaignId}/paid-unpaid-members")]
    [ResponseCache(CacheProfileName = "Default30")] // Cache for 30 seconds
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Application.DTOs.CampaignMembersResponse>> GetCampaignMembers(
        Guid campaignId,
        [FromQuery] int paidPageNumber = 1,
        [FromQuery] int paidPageSize = 20,
        [FromQuery] int unpaidPageNumber = 1,
        [FromQuery] int unpaidPageSize = 20)
    {
        logger.LogInformation("Request received to get paid/unpaid members for campaign: {CampaignId}, paidPage: {PaidPage}/{PaidSize}, unpaidPage: {UnpaidPage}/{UnpaidSize}", 
            campaignId, paidPageNumber, paidPageSize, unpaidPageNumber, unpaidPageSize);
        try
        {
            // Get campaign to access its amount
            var campaign = await purposeService.GetCampaignByIdAsync(campaignId);
            if (campaign == null)
            {
                logger.LogWarning("Campaign not found with ID: {CampaignId}", campaignId);
                return NotFound("Campaign not found.");
            }

            var allMembers = await memberService.GetAllExistingMembersAsync();
            if (allMembers == null || !allMembers.Any())
            {
                logger.LogInformation("No members found in system");
                return Ok(new Application.DTOs.CampaignMembersResponse
                {
                    PaidMembers = [],
                    UnpaidMembers = [],
                    TotalAmount = 0m
                });
            }

            var paidMembers = new List<Application.DTOs.MemberRead>();
            var unpaidMembers = new List<Application.DTOs.MemberRead>();
            decimal totalAmount = 0m;
            var campaignAmount = campaign.Amount ?? 0m;

            foreach (var member in allMembers)
            {
                // Skip the campaign beneficiary (member whose claim became this campaign)
                // Campaign.Id == Claim.Id, so if member has a claim with this campaign's ID, they're the beneficiary
                var isBeneficiary = member.Claims?.Any(c => c != null && c.Id == campaignId) ?? false;
                if (isBeneficiary)
                {
                    logger.LogDebug("Skipping member {MemberId} - they are the beneficiary of campaign {CampaignId}", 
                        member.Id, campaignId);
                    continue; // Don't include beneficiary in paid or unpaid lists
                }

                var campaignMemberships = member.Memberships?
                    .Where(c => c != null && c.CampaignId == campaignId)
                    .ToList() ?? [];

                var paidEntries = campaignMemberships
                    .Where(c => c != null
                                && c.PaymentStatus == PaymentStatus.Paid
                                && (c?.Amount ?? 0) != 0)
                    .ToList();

                if (paidEntries.Count > 0)
                {
                    var paidMember = mapper.Map<Application.DTOs.MemberRead>(member);
                    paidMember.Memberships = mapper.Map<List<Application.DTOs.ContributionReadDto>>(paidEntries);
                    paidMembers.Add(paidMember);
                    totalAmount += paidEntries.Sum(m => m?.Amount ?? 0);
                }
                else
                {
                    var unpaidEntries = campaignMemberships
                        .Where(c => c != null && c.PaymentStatus == PaymentStatus.Unpaid)
                        .ToList();

                    var unpaidMember = mapper.Map<Application.DTOs.MemberRead>(member);

                    // If no unpaid entries exist, create a synthetic one with campaign amount
                    if (unpaidEntries.Count == 0)
                    {
                        var syntheticUnpaid = new Application.DTOs.ContributionReadDto
                        {
                            Id = Guid.Empty,
                            CampaignId = campaignId,
                            CampaignName = campaign.CampaignName,
                            Amount = (long)campaignAmount,
                            MemberId = member.Id,
                            PaymentStatus = PaymentStatus.Unpaid,
                            DateOfContribution = null
                        };
                        unpaidMember.Memberships = [syntheticUnpaid];
                    }
                    else
                    {
                        unpaidMember.Memberships = mapper.Map<List<Application.DTOs.ContributionReadDto>>(unpaidEntries);
                    }

                    unpaidMembers.Add(unpaidMember);
                }
            }

            // Store totals before pagination
            var totalPaidMembers = paidMembers.Count;
            var totalUnpaidMembers = unpaidMembers.Count;

            // Validate pagination parameters
            paidPageNumber = Math.Max(1, paidPageNumber);
            paidPageSize = Math.Max(1, Math.Min(100, paidPageSize));
            unpaidPageNumber = Math.Max(1, unpaidPageNumber);
            unpaidPageSize = Math.Max(1, Math.Min(100, unpaidPageSize));

            // Apply pagination to paid members
            if (totalPaidMembers > 0)
            {
                var paidTotalPages = (int)Math.Ceiling((double)totalPaidMembers / paidPageSize);
                paidMembers = paidMembers
                    .OrderBy(m => m.LastName)
                    .ThenBy(m => m.FirstName)
                    .Skip((paidPageNumber - 1) * paidPageSize)
                    .Take(paidPageSize)
                    .ToList();

                // Add paid pagination metadata to headers
                Response.Headers["X-Paid-Total-Count"] = totalPaidMembers.ToString();
                Response.Headers["X-Paid-Page-Number"] = paidPageNumber.ToString();
                Response.Headers["X-Paid-Page-Size"] = paidPageSize.ToString();
                Response.Headers["X-Paid-Total-Pages"] = paidTotalPages.ToString();
            }

            // Apply pagination to unpaid members
            if (totalUnpaidMembers > 0)
            {
                var unpaidTotalPages = (int)Math.Ceiling((double)totalUnpaidMembers / unpaidPageSize);
                unpaidMembers = unpaidMembers
                    .OrderBy(m => m.LastName)
                    .ThenBy(m => m.FirstName)
                    .Skip((unpaidPageNumber - 1) * unpaidPageSize)
                    .Take(unpaidPageSize)
                    .ToList();

                // Add unpaid pagination metadata to headers
                Response.Headers["X-Unpaid-Total-Count"] = totalUnpaidMembers.ToString();
                Response.Headers["X-Unpaid-Page-Number"] = unpaidPageNumber.ToString();
                Response.Headers["X-Unpaid-Page-Size"] = unpaidPageSize.ToString();
                Response.Headers["X-Unpaid-Total-Pages"] = unpaidTotalPages.ToString();
            }

            logger.LogInformation("Campaign {CampaignId}: {PaidCount}/{TotalPaid} paid (page {PaidPage}), {UnpaidCount}/{TotalUnpaid} unpaid (page {UnpaidPage}), Total: {Total}",
                campaignId, paidMembers.Count, totalPaidMembers, paidPageNumber, unpaidMembers.Count, totalUnpaidMembers, unpaidPageNumber, totalAmount);

            return Ok(new Application.DTOs.CampaignMembersResponse
            {
                PaidMembers = paidMembers,
                UnpaidMembers = unpaidMembers,
                TotalAmount = totalAmount
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting campaign members for campaign: {CampaignId}", campaignId);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}