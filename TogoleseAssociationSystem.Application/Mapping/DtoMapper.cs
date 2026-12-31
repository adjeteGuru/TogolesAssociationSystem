using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.Mapping;

/// <summary>
/// Explicit mappings between persistence entities and API DTOs.
/// Keeping these assignments visible avoids runtime convention-based mapping.
/// </summary>
public static class DtoMapper
{
    public static MemberRead ToPublicCampaignMemberRead(Member source)
    {
        MemberRead member = ToMemberRead(source);
        member.Telephone = null;
        member.Email = null;
        member.Address = null;
        member.Postcode = null;
        member.City = null;
        member.NextOfKin = null;
        member.NextOfKinContact = null;
        member.Relationship = null;
        member.Claims = [];
        return member;
    }

    public static MemberRead ToMemberRead(Member source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new MemberRead
        {
            Id = source.Id,
            Title = source.Title,
            FirstName = source.FirstName ?? string.Empty,
            LastName = source.LastName ?? string.Empty,
            Telephone = source.Telephone,
            Address = source.Address,
            Postcode = source.Postcode,
            City = source.City,
            IsAdmin = source.IsAdmin,
            IsActive = source.IsActive,
            IsEligibleToClaim = source.IsEligibleToClaim,
            MembershipDate = source.MembershipDate,
            NextOfKin = source.NextOfKin,
            SharesNextOfKinContact = source.SharesNextOfKinContact,
            Email = source.Email,
            NextOfKinContact = source.NextOfKinContact,
            Relationship = source.Relationship,
            TotalClaimRemain = source.TotalClaimRemain,
            TotalContributions = source.TotalContributions,
            Memberships = source.Memberships?
                .Where(contribution => contribution is not null)
                .Select(contribution => ToContributionReadDto(contribution!))
                .ToList() ?? [],
            Claims = source.Claims?
                .Where(claim => claim is not null)
                .Select(claim => ToClaimReadDto(claim!))
                .ToList() ?? []
        };
    }

    public static Member ToMember(MemberToAdd source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new Member
        {
            // Id and navigation collections are deliberately left server-owned.
            Title = source.Title,
            FirstName = source.FirstName,
            LastName = source.LastName,
            Telephone = source.Telephone,
            Address = source.Address,
            Postcode = source.Postcode,
            City = source.City,
            IsActive = source.IsActive,
            IsEligibleToClaim = source.IsEligibleToClaim,
            MembershipDate = source.MembershipDate,
            NextOfKin = source.NextOfKin,
            Email = source.Email,
            NextOfKinContact = source.NextOfKinContact,
            Relationship = source.Relationship,
            TotalClaimRemain = source.TotalClaimRemain
        };
    }

    public static void Apply(MemberToAdd source, Member destination)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);

        destination.Title = source.Title;
        destination.FirstName = source.FirstName;
        destination.LastName = source.LastName;
        destination.Telephone = source.Telephone;
        destination.Address = source.Address;
        destination.Postcode = source.Postcode;
        destination.City = source.City;
        destination.IsActive = source.IsActive;
        destination.IsEligibleToClaim = source.IsEligibleToClaim;
        destination.MembershipDate = source.MembershipDate;
        destination.NextOfKin = source.NextOfKin;
        destination.Email = source.Email;
        destination.NextOfKinContact = source.NextOfKinContact;
        destination.Relationship = source.Relationship;
        destination.TotalClaimRemain = source.TotalClaimRemain;
    }

    public static void Apply(MemberUpdateDto source, Member destination)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);

        // Match the former MemberUpdateDto -> Member mapping surface.
        destination.Title = source.Title;
        destination.FirstName = source.FirstName;
        destination.LastName = source.LastName;
        destination.Telephone = source.Telephone;
        destination.Address = source.Address;
        destination.Postcode = source.Postcode;
        destination.City = source.City;
        destination.IsActive = source.IsActive;
        destination.NextOfKin = source.NextOfKin;
        destination.Email = source.Email;
        destination.NextOfKinContact = source.NextOfKinContact;
        destination.Relationship = source.Relationship;
    }

    public static Campaign ToCampaign(CampaignToAddDto source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new Campaign
        {
            CampaignName = source.CampaignName ?? string.Empty,
            StartDate = source.StartDate,
            Description = source.Description,
            Amount = source.Amount,
            EndDate = source.EndDate,
            EventDate = source.EventDate,
            ClaimType = source.ClaimType,
            Status = source.Status
        };
    }

    public static CampaignReadDto ToCampaignReadDto(Campaign source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new CampaignReadDto
        {
            Id = source.Id,
            CampaignName = source.CampaignName,
            BeneficiaryName = source.BeneficiaryName,
            Amount = source.Amount,
            StartDate = source.StartDate,
            Description = source.Description,
            ClaimType = source.ClaimType,
            EndDate = source.EndDate,
            EventDate = source.EventDate,
            Status = source.Status,
            TotalContributions = source.Contributions?.Sum(contribution => contribution?.Amount ?? 0) ?? 0,
            Contributions = source.Contributions?
                .Where(contribution => contribution is not null)
                .Select(contribution => ToContributionReadDto(contribution!))
                .ToList() ?? []
        };
    }

    public static ContributionReadDto ToContributionReadDto(Contribution source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new ContributionReadDto
        {
            Id = source.Id,
            CampaignId = source.CampaignId,
            Amount = source.Amount,
            Currency = source.Currency,
            DateOfContribution = source.DateOfContribution,
            MemberId = source.MemberId,
            PaymentStatus = source.PaymentStatus
        };
    }

    private static ClaimReadDto ToClaimReadDto(Claim source)
    {
        return new ClaimReadDto
        {
            Id = source.Id,
            Name = source.Name,
            Description = source.Description,
            MemberId = source.MemberId,
            ClaimType = source.ClaimType,
            NextOfKinName = source.NextOfKinName,
            NextOfKinContact = source.NextOfKinContact,
            ClaimDate = source.ClaimDate
        };
    }
}
