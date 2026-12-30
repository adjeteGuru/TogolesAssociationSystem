using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Mapping;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/campaigns")]
public class CampaignController : ControllerBase
{
    private readonly ICampaignService purposeService;
    private readonly IClaimService claimService;
    private readonly IMemberService memberService;
    private readonly ILogger<CampaignController> logger;

    public CampaignController(
        ICampaignService purposeService,
        IClaimService claimService,
        IMemberService memberService,
        ILogger<CampaignController> logger)
    {
        this.purposeService = purposeService;
        this.claimService = claimService;
        this.memberService = memberService;
        this.logger = logger;
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPost("create-campaign")]
    public async Task<IActionResult> Post(CampaignToAddDto contributionPurposeToAdd, CancellationToken cancellationToken = default)
    {
        try
        {
            if (contributionPurposeToAdd == null || string.IsNullOrWhiteSpace(contributionPurposeToAdd.CampaignName))
            {
                logger.LogWarning("Invalid campaign data provided.");
                return BadRequest();
            }

            Campaign contributionPurpose = DtoMapper.ToCampaign(contributionPurposeToAdd);

            if (contributionPurposeToAdd.ClaimType == ClaimType.Event)
            {
                decimal? amount = contributionPurposeToAdd.Amount;
                DateTime? eventDate = contributionPurposeToAdd.EventDate;
                if (!eventDate.HasValue || eventDate.Value.Date < DateTime.UtcNow.Date ||
                    eventDate.Value.Date < contributionPurposeToAdd.StartDate.Date ||
                    contributionPurposeToAdd.StartDate == default ||
                    !amount.HasValue || amount <= 0 || amount > 9999999999999999.99m ||
                    decimal.Round(amount.Value, 2) != amount ||
                    !string.IsNullOrWhiteSpace(contributionPurposeToAdd.FullName))
                    return BadRequest("An event requires a valid celebration date, positive GBP amount and no beneficiary.");

                contributionPurpose.CampaignName = contributionPurpose.CampaignName.Trim();
                if (!await purposeService.OpenEventCampaignAsync(contributionPurpose, cancellationToken))
                    return Conflict("Event campaigns are disabled or a campaign with that name is already open.");
                return CreatedAtAction(nameof(GetCampaignById), new { id = contributionPurpose.Id }, DtoMapper.ToCampaignReadDto(contributionPurpose));
            }

            if (contributionPurposeToAdd.ClaimType is not (ClaimType.Disability or ClaimType.Death) ||
                contributionPurposeToAdd.EventDate.HasValue)
                return BadRequest("Invalid member campaign type.");

            if (!TryParseFullName(contributionPurposeToAdd.FullName, out string? firstName, out string? lastName))
            {
                logger.LogWarning("Invalid full name format: '{FullName}'. Expected format: 'FirstName LastName'.", contributionPurposeToAdd.FullName);
                return BadRequest();
            }

            Member? member = await memberService.RetrieveMember(firstName, lastName);

            if (member == null)
            {
                logger.LogWarning("Campaign cannot proceed because member is not found.");
                return NotFound();
            }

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

            if (!await claimService.CreateClaimAndCampaignAsync(claimToAdd, contributionPurpose, member.FullName))
                return Conflict("The member is inactive, ineligible, or already has a claim of this type.");

            return CreatedAtAction(nameof(GetCampaignById), new { id = contributionPurpose.Id }, contributionPurpose);
        }
        catch (TogoleseSolidarity.Infrastructure.Database.LastAdministratorException ex)
        {
            return Conflict(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating a new campaign.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    /// <summary>Returns the setting controlling creation of association event campaigns.</summary>
    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet("event-settings")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<EventCampaignSettingsDto>> GetEventSettings(CancellationToken cancellationToken)
        => Ok(new EventCampaignSettingsDto(await purposeService.EventCampaignsEnabledAsync(cancellationToken)));

    /// <summary>Enables or disables creation of association event campaigns.</summary>
    [Authorize(Policy = "AdminPrivilege")]
    [HttpPut("event-settings")]
    public async Task<ActionResult<EventCampaignSettingsDto>> SetEventSettings(UpdateEventCampaignSettingsRequest settings, CancellationToken cancellationToken)
    {
        if (!settings.Enabled.HasValue) return BadRequest();
        await purposeService.SetEventCampaignsEnabledAsync(settings.Enabled.Value, cancellationToken);
        return Ok(new EventCampaignSettingsDto(settings.Enabled.Value));
    }

    [Authorize]
    [HttpGet("opened-campaigns")]
    [ResponseCache(CacheProfileName = "Short60")] // Cache for 1 minute
    public async Task<IActionResult> GetAllOpenedCampaignsAsync([FromQuery] bool includeTotals = false)
    {       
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
                    Campaigns = openedCampaigns.Select(campaign =>
                    {
                        campaign.Contributions = [];
                        return campaign;
                    }).ToList(),
                    TotalContributions = totalContributions
                };

                return Ok(response);
            }

            // Members can choose from open campaign metadata, but do not receive
            // contribution records for every other member.
            List<CampaignReadDto> campaignSummaries = openedCampaigns
                .Select(campaign =>
                {
                    CampaignReadDto summary = DtoMapper.ToCampaignReadDto(campaign);
                    summary.Contributions = [];
                    return summary;
                })
                .ToList();

            return Ok(campaignSummaries);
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
        try
        {
            IEnumerable<Campaign> closedCampaigns = await purposeService.GetAllClosedCampaignsAsync();

            if (closedCampaigns == null || !closedCampaigns.Any())
            {
                logger.LogWarning("No closed campaigns found.");
                return NotFound();
            }
            List<CampaignReadDto> campaignSummaries = closedCampaigns
                .Select(campaign =>
                {
                    CampaignReadDto summary = DtoMapper.ToCampaignReadDto(campaign);
                    summary.TotalContributions = campaign.Contributions?.Sum(contribution => contribution?.Amount ?? 0) ?? 0;
                    summary.Contributions = [];
                    return summary;
                })
                .ToList();

            return Ok(campaignSummaries);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaigns.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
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
        try
        {
            Campaign campaign = await purposeService.GetCampaignByIdAsync(id);
            if (campaign == null)
            {
                logger.LogWarning("No campaign found with ID: {Id}", id);
                return NotFound();
            }

            CampaignReadDto campaignSummary = DtoMapper.ToCampaignReadDto(campaign);
            campaignSummary.TotalContributions = campaign.Contributions?.Sum(contribution => contribution?.Amount ?? 0) ?? 0;
            campaignSummary.Contributions = [];
            return Ok(campaignSummary);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaign with ID: {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPut("{id}")]
    public async Task<IActionResult> CloseCampaign(Guid id, CampaignToUpdateDto purposeToUpdateDto)
    {
        try
        {
            bool canClose = await purposeService.CanCloseCampaignAsync(purposeToUpdateDto.Id);
            if (!canClose)
            {
                logger.LogWarning("Cannot close campaign with ID: {Id} because it does not exists.", purposeToUpdateDto.Id);
                return BadRequest();
            }
            await purposeService.CloseCampaignByIdAsync(purposeToUpdateDto.Id);

            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error closing campaign with ID: {Id}", purposeToUpdateDto.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet("unpaid-contributions")]
    public async Task<IActionResult> GetUnpaidContributionLogs()
    {
        try
        {
            IEnumerable<UnpaidContributionLog> unpaidLogs = await purposeService.FetchUnpaidContributionLogs();

            if (unpaidLogs == null || !unpaidLogs.Any())
            {
                logger.LogWarning("No unpaid contribution logs found.");
                return NotFound();
            }

            return Ok(unpaidLogs);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving unpaid contribution logs.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpDelete("remove-unpaid-log")]
    public async Task<IActionResult> RemoveUnpaidContributionLog(UnpaidToRemoveDto unpaidToRemove)
    {
        if (unpaidToRemove == null || unpaidToRemove.MemberId == Guid.Empty || unpaidToRemove.CampaignId == Guid.Empty)
        {
            logger.LogWarning("Invalid input for removing unpaid contribution log. MemberId: {MemberId}, ContributionPurposeId: {ContributionPurposeId}", unpaidToRemove?.MemberId, unpaidToRemove?.CampaignId);
            return BadRequest();
        }
        try
        {
            await purposeService.RemoveUnpaidContributionLogAsync(unpaidToRemove.MemberId, unpaidToRemove.CampaignId);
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAvailableCampaignsForMember(Guid memberId)
    {
        try
        {
            if (!IsCurrentMemberOrAdmin(memberId))
            {
                return Forbid();
            }

            IEnumerable<Campaign> allCampaigns = await purposeService.GetAllOpenedCampaignsAsync();
            if (allCampaigns == null || !allCampaigns.Any())
            {
                logger.LogWarning("No opened campaigns found");
                return Ok(new List<Campaign>());
            }

            Member? member = await memberService.GetMemberByIdAsync(memberId);
            if (member == null)
            {
                logger.LogWarning("Member not found with ID: {MemberId}", memberId);
                return NotFound();
            }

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

            List<Campaign> availableCampaigns = allCampaigns
                .Where(c => member.MembershipDate.HasValue &&
                            (c.ClaimType == ClaimType.Event
                                ? c.EventDate.HasValue && member.MembershipDate.Value.Date < c.EventDate.Value.Date
                                : c.StartDate.Date >= member.MembershipDate.Value.Date) &&
                            !paidCampaignIds.Contains(c.Id) &&
                            !memberClaimIds.Contains(c.Id))
                .ToList();

            foreach (Campaign campaign in availableCampaigns)
            {
                campaign.Contributions = [];
            }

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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUnpaidMembersGroupedByCampaign(
        [FromQuery] string? searchLastName = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {       
        try{
            IEnumerable<UnpaidContributionLog> unpaidLogs = await purposeService.FetchUnpaidContributionLogs();
            IEnumerable<Member?> allMembers = await memberService.GetAllExistingMembersAsync();
            List<Campaign> allCampaigns = (await purposeService.GetAllClosedCampaignsAsync()).ToList();
            List<Guid> unpaidCampaignIds = unpaidLogs.Select(u => u.CampaignId)
                .Concat(allCampaigns.Where(c => c.ClaimType == ClaimType.Event).Select(c => c.Id))
                .Distinct().ToList();

            // Filter members by last name if provided
            IEnumerable<Member?> filteredMembers = allMembers;
            if (!string.IsNullOrWhiteSpace(searchLastName))
            {
                filteredMembers = allMembers.Where(m =>
                    m != null && m.LastName != null &&
                    m.LastName.Contains(searchLastName, StringComparison.OrdinalIgnoreCase));
            }

            List<UnpaidMembersGroupedByCampaignResponse> grouped = new List<UnpaidMembersGroupedByCampaignResponse>();

            foreach (Guid campaignId in unpaidCampaignIds)
            {
                Campaign? campaign = allCampaigns.FirstOrDefault(c => c.Id == campaignId);
                if (campaign == null)
                {
                    continue;
                }

                // A member is only liable for a campaign that started on or after their join date.
                // Filter members: exclude those who paid, joined after the campaign started,
                // and the campaign owner (beneficiary).
                // Campaign.Id == Claim.Id, so we exclude members whose Claim.Id == campaignId
                List<MemberRead> membersForCampaign = filteredMembers
                    .Where(m => m != null &&
                        m.MembershipDate.HasValue &&
                        (campaign.ClaimType == ClaimType.Event
                            ? m.IsActive && campaign.EventDate.HasValue && m.MembershipDate.Value.Date < campaign.EventDate.Value.Date
                            : m.MembershipDate.Value.Date <= campaign.StartDate.Date) &&
                        // Exclude members who have paid for this campaign
                        (m.Memberships == null ||
                         !m.Memberships.Any(mc => mc != null && mc.CampaignId == campaignId && mc.PaymentStatus == PaymentStatus.Paid)) &&
                        // Exclude the campaign beneficiary (member whose claim became this campaign)
                        (m.Claims == null || !m.Claims.Any(c => c != null && c.Id == campaignId)))
                    .Select(m =>
                    {
                        MemberRead unpaidMember = IsAdministrator()
                            ? DtoMapper.ToMemberRead(m!)
                            : DtoMapper.ToPublicCampaignMemberRead(m!);
                        return unpaidMember;
                    })
                    .ToList();

                if (membersForCampaign.Any())
                {
                    grouped.Add(new UnpaidMembersGroupedByCampaignResponse
                    {
                        CampaignId = campaignId,
                        CampaignName = campaign?.CampaignName,
                        CampaignAmount = campaign?.Amount,
                        Members = membersForCampaign
                    });
                }
            }

            // Order by campaign ID
            List<UnpaidMembersGroupedByCampaignResponse> result = grouped.OrderBy(g => g.CampaignId).ToList();

            // Store total count before pagination
            int totalCampaigns = result.Count;

            // Validate pagination parameters
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Max(1, Math.Min(100, pageSize));

            // Apply pagination to campaign groups
            if (totalCampaigns > 0)
            {
                int totalPages = (int)Math.Ceiling((double)totalCampaigns / pageSize);

                result = result
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // Add pagination metadata to response headers
                Response.Headers["X-Total-Count"] = totalCampaigns.ToString();
                Response.Headers["X-Page-Number"] = pageNumber.ToString();
                Response.Headers["X-Page-Size"] = pageSize.ToString();
                Response.Headers["X-Total-Pages"] = totalPages.ToString();
            }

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

    private bool IsCurrentMemberOrAdmin(Guid memberId)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        string? isAdminClaim = User.Claims.FirstOrDefault(c =>
            string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
        if (bool.TryParse(isAdminClaim, out bool isAdmin) && isAdmin)
        {
            return true;
        }

        string? idClaim = User.Claims.FirstOrDefault(c =>
            c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(idClaim, out Guid currentMemberId) && currentMemberId == memberId;
    }

    private bool IsAdministrator()
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        string? isAdminClaim = User.Claims.FirstOrDefault(c =>
            string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;

        return bool.TryParse(isAdminClaim, out bool isAdmin) && isAdmin;
    }

}
