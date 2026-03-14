using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/campaigns")]
public class CampaignController(
    ICampaignService purposeService,
    IClaimService claimService,
    IMemberService memberService,
    IMapper mapper, ILogger<CampaignController> logger) : ControllerBase
{

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPost("create-campaign")]
    public async Task<IActionResult> Post(CampaignToAddDto contributionPurposeToAdd)
    {
        try
        {
            logger.LogInformation("Request received to create a new campaign.");

            if (contributionPurposeToAdd == null || string.IsNullOrWhiteSpace(contributionPurposeToAdd.CampaignName))
            {
                return BadRequest("Invalid campaign data.");
            }

            Campaign contributionPurpose = mapper.Map<Campaign>(contributionPurposeToAdd);

            if (!TryParseFullName(contributionPurposeToAdd.FullName, out string? firstName, out string? lastName))
            {
                return BadRequest("FullName must include at least a first name and a last name.");
            }

            logger.LogDebug("Attempting to retrieve member by firstName='{FirstName}', lastName='{LastName}'.", firstName, lastName);

            Member? member = await memberService.RetrieveMember(firstName, lastName);

            if (member == null)
            {
                logger.LogInformation("Campaign cannot proceed because member is not found.");
                return NotFound("Member not found.");
            }

            logger.LogInformation("Member with id {MemberId} found. Member.FullName='{FullName}'", member.Id, member.FullName);

            Claim claimToAdd = new Claim
            {
                Name = contributionPurpose.CampaignName,
                Description = contributionPurpose.Description,
                ClaimType = contributionPurposeToAdd.ClaimType,
                ClaimDate = contributionPurposeToAdd.StartDate,
                MemberId = member.Id,
                NextOfKinName = member.NextOfKin,
                NextOfKinContact = member.NextOfKinContact
            };

            logger.LogInformation("Creating claim for member {MemberId} with purpose: {PurposeName}", member.Id, contributionPurpose.CampaignName);

            bool hasExistingClaim = member.Claims?.Any(c => c != null
                                                           && c.MemberId == member.Id
                                                           && c.ClaimType == contributionPurposeToAdd.ClaimType) ?? false;

            if (hasExistingClaim)
            {
                logger.LogWarning("A claim of type {ClaimType} already exists for member {MemberId}. Cannot create duplicate claim.", contributionPurposeToAdd.ClaimType, member.Id);
                // Return 409 Conflict to indicate the resource already exists
                return Conflict("A claim of this type already exists for the member.");
            }

            await claimService.CreateClaimAsync(claimToAdd);

            logger.LogInformation("Claim created successfully for member {MemberId}", member.Id);

            Claim? createdClaim = await claimService.GetClaimByIdAsync(claimToAdd.Id);
            if (createdClaim == null)
            {
                logger.LogError("Failed to retrieve the newly created claim with id {ClaimId} for member {MemberId}", claimToAdd.Id, member.Id);
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
            }
            contributionPurpose.Id = createdClaim.Id;

            logger.LogInformation("Now Creating campaign for purpose: {CampaignId}", contributionPurpose.Id);

            await purposeService.OpenNewCampaignAsync(contributionPurpose, member.FullName);

            logger.LogInformation("Campaign created successfully with id: {CampaignId}", contributionPurpose.Id);

            return CreatedAtAction(nameof(GetCampaignById), new { id = contributionPurpose.Id }, contributionPurpose);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating a new campaign.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("opened-campaigns")]
    [ResponseCache(CacheProfileName = "Short60")] // Cache for 1 minute
    public async Task<IActionResult> GetAllOpenedCampaignsAsync([FromQuery] bool includeTotals = false)
    {
        logger.LogInformation("Request received to retrieve all opened campaigns, includeTotals: {IncludeTotals}", includeTotals);
        try
        {
            IEnumerable<Campaign> openedCampaigns = await purposeService.GetAllOpenedCampaignsAsync();

            if (openedCampaigns == null || !openedCampaigns.Any())
            {
                logger.LogWarning("No campaigns found.");
                return NotFound();
            }

            // If totals requested, return CampaignListResponse with pre-calculated total
            if (includeTotals)
            {
                long totalContributions = openedCampaigns
                    .Where(c => c.Contributions != null)
                    .SelectMany(c => c.Contributions!)
                    .Sum(cont => cont?.Amount ?? 0);

                CampaignListResponse response = new()
                {
                    Campaigns = [.. openedCampaigns],
                    TotalContributions = totalContributions
                };

                logger.LogInformation("Successfully retrieved {Count} opened campaigns with total contributions: {Total}", 
                    openedCampaigns.Count(), totalContributions);
                return Ok(response);
            }

            logger.LogInformation("Successfully retrieved {Count} opened campaigns.", openedCampaigns.Count());
            return Ok(openedCampaigns);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving campaigns.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("closed-campaigns")]
    public async Task<IActionResult> GetAllClosedCampaignsAsync()
    {
        logger.LogInformation("Request received to retrieve all closed campaigns.");
        try
        {
            IEnumerable<Campaign> closedCampaigns = await purposeService.GetAllClosedCampaignsAsync();

            if (closedCampaigns == null || !closedCampaigns.Any())
            {
                return NotFound();
            }
            logger.LogInformation("Successfully retrieved all closed campaigns.");
            return Ok(closedCampaigns);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaigns.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }
    }

    [Authorize]
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCampaignById(Guid id)
    {
        logger.LogInformation("Request received to retrieve campaign.");
        try
        {
            Campaign campaign = await purposeService.GetCampaignByIdAsync(id);
            if (campaign == null)
            {
                logger.LogWarning("No campaign found with ID: {Id}", id);
                return NotFound();
            }

            logger.LogInformation("Successfully retrieved campaign with ID: {Id}", id);
            return Ok(campaign);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaign with ID: {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPut("{id}")]
    public async Task<IActionResult> CloseCampaign(Guid id, CampaignToUpdateDto purposeToUpdateDto)
    {
        logger.LogInformation("Request received to close campaign with ID: {Id}", purposeToUpdateDto.Id);
        try
        {
            bool canClose = await purposeService.CanCloseCampaignAsync(purposeToUpdateDto.Id);
            if (!canClose)
            {
                logger.LogWarning("Cannot close campaign with ID: {Id} because it does not exists.", purposeToUpdateDto.Id);
                return BadRequest();
            }
            await purposeService.CloseCampaignByIdAsync(purposeToUpdateDto.Id);
            logger.LogInformation("Successfully closed campaign with ID: {Id}", purposeToUpdateDto.Id);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error closing campaign with ID: {Id}", purposeToUpdateDto.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("unpaid-contributions")]
    public async Task<IActionResult> GetUnpaidContributionLogs()
    {
        logger.LogInformation("Request received to retrieve unpaid contribution logs.");
        try
        {
            IEnumerable<UnpaidContributionLog> unpaidLogs = await purposeService.FetchUnpaidContributionLogs();

            if (unpaidLogs == null || !unpaidLogs.Any())
            {
                logger.LogWarning("No unpaid contribution logs found.");
                return NotFound();
            }

            logger.LogInformation("Successfully retrieved unpaid contribution logs.");

            return Ok(unpaidLogs);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving unpaid contribution logs.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpDelete("remove-unpaid-log")]
    public async Task<IActionResult> RemoveUnpaidContributionLog(UnpaidToRemoveDto unpaidToRemove)
    {
        logger.LogInformation("Request received to remove unpaid contribution log for MemberId: {MemberId}, ContributionPurposeId: {ContributionPurposeId}", unpaidToRemove.MemberId, unpaidToRemove.CampaignId);
        if (unpaidToRemove == null || unpaidToRemove.MemberId == Guid.Empty || unpaidToRemove.CampaignId == Guid.Empty)
        {
            return BadRequest("Invalid data provided.");
        }
        try
        {
            await purposeService.RemoveUnpaidContributionLogAsync(unpaidToRemove.MemberId, unpaidToRemove.CampaignId);
            logger.LogInformation("Successfully removed unpaid contribution log for MemberId: {MemberId}, ContributionPurposeId: {ContributionPurposeId}", unpaidToRemove.MemberId, unpaidToRemove.CampaignId);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing unpaid contribution log for MemberId: {MemberId}, ContributionPurposeId: {ContributionPurposeId}", unpaidToRemove.MemberId, unpaidToRemove.CampaignId);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("members/{memberId}/available-campaigns")]
    [ResponseCache(CacheProfileName = "Default30")] // Cache for 30 seconds
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAvailableCampaignsForMember(Guid memberId)
    {
        logger.LogInformation("Request received to get available campaigns for member: {MemberId}", memberId);
        try
        {
            IEnumerable<Campaign> allCampaigns = await purposeService.GetAllOpenedCampaignsAsync();
            if (allCampaigns == null || !allCampaigns.Any())
            {
                logger.LogInformation("No opened campaigns found");
                return Ok(new List<Campaign>());
            }

            // Log all campaign IDs for debugging
            logger.LogInformation("All opened campaign IDs: {CampaignIds}",
                string.Join(", ", allCampaigns.Select(c => c.Id)));

            Member? member = await memberService.GetMemberByIdAsync(memberId);
            if (member == null)
            {
                logger.LogWarning("Member not found with ID: {MemberId}", memberId);
                return Ok(allCampaigns); // Return all campaigns if member not found
            }

            // Log member details for debugging
            logger.LogInformation("Member {MemberId} loaded. Memberships count: {MembershipCount}, Claims count: {ClaimCount}",
                memberId, member.Memberships?.Count ?? 0, member.Claims?.Count ?? 0);

            // Filter out campaigns the member has already paid for
            HashSet<Guid> paidCampaignIds = member.Memberships?
                .Where(m => m != null && m.PaymentStatus == PaymentStatus.Paid)
                .Select(m => m.CampaignId)
                .ToHashSet() ?? new HashSet<Guid>();

            // Filter out campaigns where the member is the beneficiary (claim holder)
            // Campaign.Id == Claim.Id, and we don't want members to contribute to their own claims
            HashSet<Guid> memberClaimIds = member.Claims?
                .Where(c => c != null)
                .Select(c => c.Id)
                .ToHashSet() ?? new HashSet<Guid>();

            // Log the claim IDs for debugging
            if (memberClaimIds.Any())
            {
                logger.LogInformation("Member {MemberId} has claims with IDs: {ClaimIds}",
                    memberId, string.Join(", ", memberClaimIds));
            }

            var availableCampaigns = allCampaigns
                .Where(c => !paidCampaignIds.Contains(c.Id) && !memberClaimIds.Contains(c.Id))
                .ToList();

            logger.LogInformation("Member {MemberId} has {AvailableCount} available campaigns (out of {TotalCount} total). Excluded: {PaidCount} paid, {ClaimCount} own claims",
                memberId, availableCampaigns.Count, allCampaigns.Count(), paidCampaignIds.Count, memberClaimIds.Count);

            return Ok(availableCampaigns);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting available campaigns for member: {MemberId}", memberId);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("unpaid-grouped")]
    [ResponseCache(CacheProfileName = "Default30")] // Cache for 30 seconds
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUnpaidMembersGroupedByCampaign(
        [FromQuery] string? searchLastName = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        logger.LogInformation("Request received to get unpaid members grouped by campaign with filter: {SearchLastName}", searchLastName);
        try
        {
            IEnumerable<UnpaidContributionLog> unpaidLogs = await purposeService.FetchUnpaidContributionLogs();
            var unpaidCampaignIds = unpaidLogs.Select(u => u.CampaignId).Distinct().ToList();

            if (!unpaidCampaignIds.Any())
            {
                logger.LogInformation("No unpaid campaigns found");
                return Ok(new List<Application.DTOs.UnpaidMembersGroupedByCampaignResponse>());
            }

            IEnumerable<Member?> allMembers = await memberService.GetAllExistingMembersAsync();
            IEnumerable<Campaign> allCampaigns = await purposeService.GetAllClosedCampaignsAsync();

            // Filter members by last name if provided
            IEnumerable<Member?> filteredMembers = allMembers;
            if (!string.IsNullOrWhiteSpace(searchLastName))
            {
                filteredMembers = allMembers.Where(m =>
                    m != null && m.LastName != null &&
                    m.LastName.Contains(searchLastName, StringComparison.OrdinalIgnoreCase));
            }

            var grouped = new List<Application.DTOs.UnpaidMembersGroupedByCampaignResponse>();

            foreach (Guid campaignId in unpaidCampaignIds)
            {
                Campaign? campaign = allCampaigns.FirstOrDefault(c => c.Id == campaignId);

                // Filter members: exclude those who paid AND the campaign owner (beneficiary)
                // Campaign.Id == Claim.Id, so we exclude members whose Claim.Id == campaignId
                var membersForCampaign = filteredMembers
                    .Where(m => m != null &&
                        // Exclude members who have paid for this campaign
                        (m.Memberships == null ||
                         !m.Memberships.Any(mc => mc != null && mc.CampaignId == campaignId && mc.DateOfContribution != null)) &&
                        // Exclude the campaign beneficiary (member whose claim became this campaign)
                        (m.Claims == null || !m.Claims.Any(c => c != null && c.Id == campaignId)))
                    .Select(m => mapper.Map<Application.DTOs.MemberRead>(m))
                    .ToList();

                if (membersForCampaign.Any())
                {
                    grouped.Add(new Application.DTOs.UnpaidMembersGroupedByCampaignResponse
                    {
                        CampaignId = campaignId,
                        CampaignName = campaign?.CampaignName,
                        CampaignAmount = campaign?.Amount,
                        Members = membersForCampaign
                    });
                }
            }

            // Order by campaign ID
            var result = grouped.OrderBy(g => g.CampaignId).ToList();

            // Store total count before pagination
            var totalCampaigns = result.Count;

            // Validate pagination parameters
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Max(1, Math.Min(100, pageSize));

            // Apply pagination to campaign groups
            if (totalCampaigns > 0)
            {
                var totalPages = (int)Math.Ceiling((double)totalCampaigns / pageSize);

                result = result
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // Add pagination metadata to response headers
                Response.Headers["X-Total-Count"] = totalCampaigns.ToString();
                Response.Headers["X-Page-Number"] = pageNumber.ToString();
                Response.Headers["X-Page-Size"] = pageSize.ToString();
                Response.Headers["X-Total-Pages"] = totalPages.ToString();

                logger.LogInformation("Pagination applied: Page {Page} of {TotalPages}, showing {Count} of {Total} campaign groups",
                    pageNumber, totalPages, result.Count, totalCampaigns);
            }

            logger.LogInformation("Found {GroupCount} campaigns with unpaid members (page {Page})", result.Count, pageNumber);
            return Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting unpaid members grouped by campaign");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    private static bool TryParseFullName(string? fullName, out string firstName, out string lastName)
    {
        firstName = string.Empty;
        lastName = string.Empty;

        if (string.IsNullOrWhiteSpace(fullName))
            return false;

        // Split on any whitespace, remove empty entries
        string[] parts = Regex.Split(fullName.Trim(), @"\s+")
                         .Where(p => !string.IsNullOrWhiteSpace(p))
                         .ToArray();

        if (parts.Length < 2)
            return false;

        firstName = parts[0];
        lastName = parts[^1]; // last token as last name (handles middle names)
        return true;
    }
}
