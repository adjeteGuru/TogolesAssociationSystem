using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Mapping;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;


namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/members")]
public class MemberController(
    IMemberService memberService,
    IMembershipService membershipService,
    IClaimService claimService,
    ICampaignService purposeService,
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
    public async Task<ActionResult<IEnumerable<MemberRead>>> GetAllMembersAsync(
        [FromQuery] string? filter,
        [FromQuery(Name = "currentPage")] int pageNumber = DefaultPageNumber,
        [FromQuery(Name = "itemsPerPage")] int pageSize = DefaultPageSize)
    {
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
                return Ok(Array.Empty<MemberRead>());
            }

            IEnumerable<Contribution?> contributions = await membershipService.GetContributionsAsync();
            IEnumerable<Claim?> claims = await claimService.GetClaimsAsync();

            int totalCount = await memberService.CountMembersAsync(filter);
            Response.Headers["X-Total-Count"] = totalCount.ToString();

            if (!contributions.Any() || !claims.Any())
            {
                return Ok(members.Select(member => DtoMapper.ToMemberRead(member!)));
            }

            members = members.Select(member =>
            {
                member!.Memberships = [.. contributions.Where(c => c != null && c.MemberId == member.Id)];
                member.Claims = [.. claims.Where(c => c != null && c.MemberId == member.Id)];
                return member;
            }).ToList()!;

            return Ok(members.Select(member => DtoMapper.ToMemberRead(member!)));
        }
        catch (Exception ex)
        {
            logger.LogWarning("Error retrieving members. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet("all-members")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<MemberRead>>> GetAll()
    {
        try
        {
            IEnumerable<MemberRead> members = (await memberService.GetAllExistingMembersAsync())
                .Where(member => member != null)
                .Select(member => DtoMapper.ToMemberRead(member!));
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MemberRead>> GetMemberById(
        Guid id,
        [FromQuery] bool excludeZeroAmounts = false,
        [FromQuery] bool includeTotals = true,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            Member? member = await memberService.GetMemberByIdAsync(id);
            if (member is null)
            {
                logger.LogWarning("No member found with ID: {Id}", id);
                return NotFound();
            }

            if (!IsCurrentMemberOrAdmin(member.Id))
            {
                return Forbid();
            }

            // Filter out zero amount contributions if requested
            if (excludeZeroAmounts && member.Memberships != null)
            {
                member.Memberships = [.. member.Memberships.Where(m => m != null && m.Amount != 0)];
            }

            // Store total count BEFORE pagination
            int totalContributions = member.Memberships?.Count ?? 0;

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

                int totalPages = (int)Math.Ceiling((double)totalContributions / pageSize);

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
            }

            return Ok(DtoMapper.ToMemberRead(member));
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
    public async Task<ActionResult<MemberRead>> CreateNewMemberAsync([FromBody] MemberToAdd memberToAdd, CancellationToken cancellationToken = default)
    {
        if (memberToAdd is null)
        {
            logger.LogWarning("Member to add is null.");
            return BadRequest();
        }
        try
        {
            Guid? currentMemberId = GetCurrentMemberId();
            string? authenticatedEmail = User.Claims.FirstOrDefault(c =>
                c.Type == "email" || c.Type == System.Security.Claims.ClaimTypes.Email)?.Value;
            bool completingOwnProfile = !string.IsNullOrWhiteSpace(authenticatedEmail) &&
                string.Equals(authenticatedEmail, memberToAdd.Email?.Trim(), StringComparison.OrdinalIgnoreCase);

            if (!IsAdministrator() || completingOwnProfile)
            {
                if (!currentMemberId.HasValue)
                {
                    return Forbid();
                }

                Member? currentMember = await memberService.GetMemberByIdAsync(currentMemberId.Value);
                if (currentMember == null ||
                    string.IsNullOrWhiteSpace(memberToAdd.Email) ||
                    !string.Equals(currentMember.Email, memberToAdd.Email.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                if (memberToAdd.SelectedNextOfKinId is Guid selectedId)
                {
                    var contacts = await memberService.FindNextOfKinAsync(currentMember.Id, memberToAdd.NextOfKin?.Trim() ?? "", cancellationToken, selectedId);
                    var contact = contacts.SingleOrDefault();
                    if (contact is null)
                        return Problem(statusCode: StatusCodes.Status409Conflict, detail: "This contact is no longer available. Search again or choose manual entry.");

                    memberToAdd.NextOfKin = $"{contact.FirstName?.Trim()} {contact.LastName?.Trim()}";
                    memberToAdd.NextOfKinContact = contact.Telephone;
                }

                // Profile completion updates only the authenticated member. Keep
                // account privileges, membership date, claims, and contributions server-owned.
                currentMember.Title = memberToAdd.Title;
                currentMember.FirstName = memberToAdd.FirstName;
                currentMember.LastName = memberToAdd.LastName;
                currentMember.Telephone = memberToAdd.Telephone;
                currentMember.Address = memberToAdd.Address;
                currentMember.Postcode = memberToAdd.Postcode;
                currentMember.City = memberToAdd.City;
                currentMember.NextOfKin = memberToAdd.NextOfKin;
                currentMember.NextOfKinContact = memberToAdd.NextOfKinContact;
                currentMember.Relationship = memberToAdd.Relationship;

                await memberService.UpdateMember(currentMember);
                return Ok(DtoMapper.ToMemberRead(currentMember));
            }

            Guid? existingMemberId = await memberService.CheckExistMemberByDetailsAsync(
                memberToAdd.FirstName, memberToAdd.LastName, memberToAdd.Email);

            if (existingMemberId is not null && existingMemberId != Guid.Empty)
            {
                // Update the existing member instead of creating a duplicate
                Member? existingMember = await memberService.GetMemberByIdAsync(existingMemberId.Value);
                if (existingMember != null)
                {
                    DtoMapper.Apply(memberToAdd, existingMember);
                    await memberService.UpdateMemberWithStatus(existingMember);

                    return Ok(DtoMapper.ToMemberRead(existingMember));
                }
                // If lookup failed unexpectedly, fall through to create new
                logger.LogWarning("Member existence reported but member fetch returned null for ID: {Id}", existingMemberId);
            }

            Member member = DtoMapper.ToMember(memberToAdd);
            await memberService.CreateMember(member);

            return CreatedAtAction(nameof(GetMemberById), new { id = member.Id }, DtoMapper.ToMemberRead(member));
        }
        catch (LastAdministratorException ex)
        {
            return Conflict(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError("Error creating new member. Error: {ErrorMessage}", ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    /// <summary>Finds opted-in, active next-of-kin contacts by a first name, surname or full name prefix.</summary>
    [Authorize]
    [HttpGet("next-of-kin")]
    [EnableRateLimiting("NextOfKinLookup")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<NextOfKinContactResponse[]>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NextOfKinContactResponse[]>> FindNextOfKinAsync(
        [FromQuery] string name, CancellationToken cancellationToken)
    {
        if (GetCurrentMemberId() is not Guid requesterId) return Forbid();
        name = string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (name.Length is < 3 or > 200)
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Enter 3 to 200 characters of the member's name.");

        var matches = await memberService.FindNextOfKinAsync(requesterId, name, cancellationToken);
        return Ok(matches.Select(m => new NextOfKinContactResponse(m.Id,
            $"{m.FirstName?.Trim()} {m.LastName?.Trim()}", m.Telephone!)).ToArray());
    }

    /// <summary>Updates the signed-in member's own next-of-kin contact sharing preference.</summary>
    [Authorize]
    [HttpPut("next-of-kin/sharing")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetNextOfKinSharingAsync(UpdateNextOfKinSharingRequest request, CancellationToken cancellationToken)
    {
        if (GetCurrentMemberId() is not Guid memberId) return Forbid();
        if (request.Enabled is not bool enabled)
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Specify whether to share your contact details.");

        return await memberService.SetNextOfKinSharingAsync(memberId, enabled, cancellationToken)
            ? NoContent()
            : Problem(statusCode: StatusCodes.Status404NotFound, detail: "Your active member profile was not found.");
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpGet("name")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Guid>> CheckExistMemberByName(string firstname, string lastname, string? email = null)
    {
        try
        {
            Guid? memberId = await memberService.CheckExistMemberByDetailsAsync(firstname, lastname, email);

            if (memberId is null || memberId == Guid.Empty)
            {
                logger.LogWarning("No member found with the provided details.");
                return NotFound();
            }

            return Ok(memberId);
        }
        catch (Exception ex)
        {
            logger.LogError("Error checking member existence. Error: {ErrorMessage}", ex.Message);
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
        if (memberUpdateDto == null || memberUpdateDto.Id != id)
        {
            logger.LogWarning("Invalid patch data provided.");
            return BadRequest();
        }

        try
        {
            Member? existingMember = await memberService.GetMemberByIdAsync(id);
            if (existingMember is null)
            {
                logger.LogWarning("No member found with ID: {Id}", id);
                return NotFound();
            }

            if (!IsCurrentMemberOrAdmin(existingMember.Id))
            {
                return Forbid();
            }

            if (IsAdministrator())
            {
                DtoMapper.Apply(memberUpdateDto, existingMember);
            }
            else
            {
                existingMember.Title = memberUpdateDto.Title;
                existingMember.FirstName = memberUpdateDto.FirstName;
                existingMember.LastName = memberUpdateDto.LastName;
                existingMember.Telephone = memberUpdateDto.Telephone;
                existingMember.Address = memberUpdateDto.Address;
                existingMember.Postcode = memberUpdateDto.Postcode;
                existingMember.City = memberUpdateDto.City;
                existingMember.NextOfKin = memberUpdateDto.NextOfKin;
                existingMember.NextOfKinContact = memberUpdateDto.NextOfKinContact;
                existingMember.Relationship = memberUpdateDto.Relationship;
            }

            try
            {
                if (IsAdministrator())
                    await memberService.UpdateMemberWithStatus(existingMember);
                else
                    await memberService.UpdateMember(existingMember);
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogError("Concurrency conflict when patching member with ID: {Id}", id);
                return Conflict("The member was updated by another user. Please reload and try again.");
            }

            return NoContent();
        }
        catch (LastAdministratorException ex)
        {
            return Conflict(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError("Error patching member by ID: {Id}. Error: {ErrorMessage}", id, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize(Policy = "AdminPrivilege")]
    [HttpPatch("update-status")]
    public async Task<ActionResult<Member>> UpdateContributionStatus(UpdateUnpaidMemberContributionStatusDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            if (dto == null || dto.ContributionId == Guid.Empty)
            {
                logger.LogWarning("Invalid data provided for updating contribution status.");
                return BadRequest();
            }

            Contribution? contribution = await membershipService.GetMembershipByIdAsync(dto.ContributionId);
            Campaign campaign = await purposeService.GetCampaignByIdAsync(contribution?.CampaignId ?? dto.CampaignId);
            if (campaign.ClaimType == ClaimType.Event)
            {
                if (dto.CampaignId != campaign.Id || (contribution is not null && contribution.MemberId != dto.MemberId) ||
                    dto.PaymentStatus != PaymentStatus.Paid || !campaign.Amount.HasValue ||
                    dto.Amount != campaign.Amount.Value * 100 ||
                    !string.Equals(dto.Currency, "GBP", StringComparison.OrdinalIgnoreCase))
                    return BadRequest("Event payments must match the fixed campaign amount in GBP.");

                var payment = new Contribution
                {
                    Id = dto.ContributionId, CampaignId = dto.CampaignId, MemberId = dto.MemberId,
                    Amount = dto.Amount!.Value, Currency = dto.Currency,
                    PaymentStatus = dto.PaymentStatus, DateOfContribution = dto.DateOfContribution
                };
                if (!await membershipService.RecordEventPaymentAsync(payment, cancellationToken))
                    return Conflict("The member is not eligible or has already paid for this event.");
                return NoContent();
            }
            if (contribution == null)
            {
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
            }
            else if (dto.PaymentStatus == PaymentStatus.Paid && contribution.PaymentStatus != PaymentStatus.Paid)
            {
                contribution.PaymentStatus = PaymentStatus.Paid;
                contribution.Amount = dto.Amount ?? contribution.Amount;
                contribution.DateOfContribution = dto.DateOfContribution;
                if (!string.IsNullOrEmpty(dto.Currency))
                {
                    contribution.Currency = dto.Currency;
                }

                await membershipService.UpdateMembershipAsync(contribution);
            }
            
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
    public async Task<ActionResult<MemberRead>> GetMemberByEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            logger.LogWarning("Email parameter is null or empty.");
            return BadRequest("Email parameter is required.");
        }
        try
        {
            Member? member = await memberService.GetMemberByEmail(email);
            if (member is null)
            {
                logger.LogWarning("No member found with email: {Email}", email);
                return NotFound();
            }

            if (!IsCurrentMemberOrAdmin(member.Id))
            {
                return Forbid();
            }

            return Ok(DtoMapper.ToMemberRead(member));
        }
        catch (Exception ex)
        {
            logger.LogError("Error retrieving member by email: {Email}. Error: {ErrorMessage}", email, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [Authorize]
    [HttpGet("campaigns/{campaignId}/paid-unpaid-members")]
    public async Task<IActionResult> GetCampaignPaidUnpaidMembers(
        Guid campaignId,
        [FromQuery] int paidPageNumber = 1,
        [FromQuery] int paidPageSize = 20,
        [FromQuery] int unpaidPageNumber = 1,
        [FromQuery] int unpaidPageSize = 20,
        [FromQuery] bool bypassCache = false)
    {        
        if (bypassCache)
        {
            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";
        }
        
        try
        {
            Campaign campaign = await purposeService.GetCampaignByIdAsync(campaignId);
            if (campaign == null)
            {
                logger.LogWarning("Campaign not found with ID: {CampaignId}", campaignId);
                return NotFound("Campaign not found.");
            }

            IEnumerable<Member?> allMembers = bypassCache 
                ? await memberService.GetAllExistingMembersFreshAsync()
                : await memberService.GetAllExistingMembersAsync();

            List<MemberRead> paidMembers = new List<MemberRead>();
            List<MemberRead> unpaidMembers = new List<MemberRead>();
            decimal totalAmount = 0m;
            decimal campaignAmount = campaign.Amount ?? 0m;

            foreach (Member? member in allMembers)
            {
                bool isBeneficiary = member.Claims?.Any(c => c != null && c.Id == campaignId) ?? false;
                
                if (isBeneficiary)
                {
                    logger.LogDebug("Skipping member {MemberId} - beneficiary of campaign {CampaignId}", 
                        member.Id, campaignId);
                    continue;
                }

                List<Contribution?> campaignMemberships = member.Memberships?
                    .Where(c => c != null && c.CampaignId == campaignId)
                    .ToList() ?? [];

                List<Contribution?> paidEntries = [.. campaignMemberships
                    .Where(c => c != null
                                && c.PaymentStatus == PaymentStatus.Paid
                                && (c?.Amount ?? 0) != 0)];

                if (paidEntries.Count > 0)
                {
                    MemberRead paidMember = IsAdministrator()
                        ? DtoMapper.ToMemberRead(member)
                        : DtoMapper.ToPublicCampaignMemberRead(member);
                    paidMember.Memberships = paidEntries
                        .Where(entry => entry is not null)
                        .Select(entry => DtoMapper.ToContributionReadDto(entry!))
                        .ToList();
                    paidMembers.Add(paidMember);
                    totalAmount += paidEntries.Sum(m => m?.Amount ?? 0);
                }
                else
                {
                    // Do not assign campaigns that started before the member joined.
                    if (!member.MembershipDate.HasValue ||
                        (campaign.ClaimType == ClaimType.Event
                            ? !member.IsActive || !campaign.EventDate.HasValue || member.MembershipDate.Value.Date >= campaign.EventDate.Value.Date
                            : member.MembershipDate.Value.Date > campaign.StartDate.Date))
                    {
                        continue;
                    }

                    List<Contribution?> unpaidEntries = [.. campaignMemberships.Where(c => c != null && c.PaymentStatus == PaymentStatus.Unpaid)];

                    MemberRead unpaidMember = IsAdministrator()
                        ? DtoMapper.ToMemberRead(member)
                        : DtoMapper.ToPublicCampaignMemberRead(member);

                    if (unpaidEntries.Count == 0)
                    {
                        ContributionReadDto syntheticUnpaid = new ContributionReadDto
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
                        unpaidMember.Memberships = unpaidEntries
                            .Where(entry => entry is not null)
                            .Select(entry => DtoMapper.ToContributionReadDto(entry!))
                            .ToList();
                    }

                    unpaidMembers.Add(unpaidMember);
                }
            }

            var archivedPayments = (campaign.Contributions ?? [])
                .Where(c => c != null && c.MemberId == null && c.ArchivedContributorId.HasValue
                    && c.PaymentStatus == PaymentStatus.Paid && c.Amount != 0)
                .GroupBy(c => c.ArchivedContributorId!.Value);
            foreach (var group in archivedPayments)
            {
                Contribution first = group.First();
                paidMembers.Add(new MemberRead
                {
                    FirstName = first.ArchivedFirstName ?? string.Empty,
                    LastName = first.ArchivedLastName ?? string.Empty,
                    Memberships = group.Select(DtoMapper.ToContributionReadDto).ToList()
                });
                totalAmount += group.Sum(c => c.Amount);
            }

            int totalPaidMembers = paidMembers.Count;
            int totalUnpaidMembers = unpaidMembers.Count;

            // Validate pagination parameters
            paidPageNumber = Math.Max(1, paidPageNumber);
            paidPageSize = Math.Max(1, Math.Min(100, paidPageSize));
            unpaidPageNumber = Math.Max(1, unpaidPageNumber);
            unpaidPageSize = Math.Max(1, Math.Min(100, unpaidPageSize));

            // Apply pagination to paid members
            if (totalPaidMembers > 0)
            {
                int paidTotalPages = (int)Math.Ceiling((double)totalPaidMembers / paidPageSize);
                paidMembers = [.. paidMembers
                    .OrderBy(m => m.LastName)
                    .ThenBy(m => m.FirstName)
                    .Skip((paidPageNumber - 1) * paidPageSize)
                    .Take(paidPageSize)];

                // Add paid pagination metadata to headers
                Response.Headers["X-Paid-Total-Count"] = totalPaidMembers.ToString();
                Response.Headers["X-Paid-Page-Number"] = paidPageNumber.ToString();
                Response.Headers["X-Paid-Page-Size"] = paidPageSize.ToString();
                Response.Headers["X-Paid-Total-Pages"] = paidTotalPages.ToString();
            }

            // Apply pagination to unpaid members
            if (totalUnpaidMembers > 0)
            {
                int unpaidTotalPages = (int)Math.Ceiling((double)totalUnpaidMembers / unpaidPageSize);
                unpaidMembers = [.. unpaidMembers
                    .OrderBy(m => m.LastName)
                    .ThenBy(m => m.FirstName)
                    .Skip((unpaidPageNumber - 1) * unpaidPageSize)
                    .Take(unpaidPageSize)];

                // Add unpaid pagination metadata to headers
                Response.Headers["X-Unpaid-Total-Count"] = totalUnpaidMembers.ToString();
                Response.Headers["X-Unpaid-Page-Number"] = unpaidPageNumber.ToString();
                Response.Headers["X-Unpaid-Page-Size"] = unpaidPageSize.ToString();
                Response.Headers["X-Unpaid-Total-Pages"] = unpaidTotalPages.ToString();
            }

            return Ok(new CampaignMembersResponse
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

    private bool IsCurrentMemberOrAdmin(Guid memberId)
    {
        return IsAdministrator() || GetCurrentMemberId() == memberId;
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

    private Guid? GetCurrentMemberId()
    {
        string? idClaim = User.Claims.FirstOrDefault(c =>
            c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(idClaim, out Guid memberId) ? memberId : null;
    }
}