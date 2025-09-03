using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.API.Extensions;

public static class MemberExtensions
{
    public static List<MemberRead> ConvertToDto(this IEnumerable<Member> members)
    {
        return (
            from member in members
            select new MemberRead
            {
                Id = member.Id,
                FirstName = member.FirstName ?? string.Empty,
                LastName = member.LastName ?? string.Empty,
                Telephone = member.Telephone,
                Address = member.Address,
                Postcode = member.Postcode,
                City = member.City,
                NextOfKin = member.NextOfKin,
                Email = member.Email,
                NextOfKinContact = member.NextOfKinContact,
                Relationship = member.Relationship,
                IsActive = member.IsActive,
                IsAdmin = member.IsAdmin,
                DateOfBirth = member.DateOfBirth,
                IsEligibleToClaim = member.IsEligibleToClaim,
                MembershipDate = member.MembershipDate,
                TotalClaimRemain = member.TotalClaimRemain,
                Title = member.Title,
                Memberships = null,
                Claims = null
            }).ToList();
    }

    public static List<MemberRead> ConvertToDto(this IEnumerable<Member> members, IEnumerable<MembershipContributionReadDto> membershipsDto, IEnumerable<ClaimReadDto> claimReadDtos)
    {
        return members.Select(member => new MemberRead
        {
            Id = member.Id,
            FirstName = member.FirstName ?? string.Empty,
            LastName = member.LastName ?? string.Empty,
            Telephone = member.Telephone,
            Address = member.Address,
            Postcode = member.Postcode,
            City = member.City,
            NextOfKin = member.NextOfKin,
            Email = member.Email,
            NextOfKinContact = member.NextOfKinContact,
            Relationship = member.Relationship,
            IsActive = member.IsActive,
            IsAdmin = member.IsAdmin,
            DateOfBirth = member.DateOfBirth,
            IsEligibleToClaim = member.IsEligibleToClaim,
            MembershipDate = member.MembershipDate,
            TotalClaimRemain = member.TotalClaimRemain,
            Title = member.Title,
            Memberships = membershipsDto.Where(m => m.MemberId == member.Id).ToList(),
            Claims = claimReadDtos.Where(c => c.MemberId == member.Id).ToList()
        }).ToList();
    }

    //public static List<MembershipContributionReadDto> ConvertToDto(this List<MembershipContribution> membership)
    //{
    //    var contributions = new List<MembershipContributionReadDto>();
    //    foreach (var item in membership)
    //    {
    //        contributions.Add(new MembershipContributionReadDto
    //        {
    //            Id = item.Id,
    //            ContributionName = item.ContributionName,
    //            Amount = item.Amount,
    //            DateOfContribution = item.DateOfContribution,
    //            MemberId = item.MemberId
    //        });
    //    }
    //    return contributions;
    //}

    public static List<MembershipContributionReadDto> ConvertToDto(this IEnumerable<MembershipContribution> memberships)
    {
        return memberships.Select(item => new MembershipContributionReadDto
        {
            Id = item.Id,
            ContributionName = item.ContributionName,
            Amount = item.Amount,
            DateOfContribution = item.DateOfContribution,
            MemberId = item.MemberId
        }).ToList();
    }

    public static List<ClaimReadDto> ConvertToDto(this IEnumerable<Claim> claims)
    {
        return claims.Select(claim => new ClaimReadDto
        {
            Id = claim.Id,
            Name = claim.Name,
            Description = claim.Description,
            MemberId = claim.MemberId,
            ClaimDate = claim.ClaimDate,
            ClaimType = claim.ClaimType,
            NextOfKinName = claim.NextOfKinName,
            NextOfKinContact = claim.NextOfKinContact
        }).ToList();
    }

    public static Member ConvertToDto(this MembershipContributionToAdd membership)
    {
        return new Member
        {
            FirstName = membership.MemberFirstName ?? string.Empty,
            LastName = membership.MemberLastName ?? string.Empty,
        };
    }

    public static Member ConvertToDto(this ClaimToAdd claimToAdd)
    {
        return new Member
        {
            FirstName = claimToAdd.MemberFirstName ?? string.Empty,
            LastName = claimToAdd.MemberLastName ?? string.Empty,
            NextOfKin = claimToAdd.NextOfKinName ?? string.Empty,
            NextOfKinContact = claimToAdd.NextOfKinContact ?? string.Empty,
            Id = claimToAdd.MemberId
        };
    }

    public static MembershipContribution ConvertToDto(this MembershipContributionToAdd membership, Member member)
    {
        return new MembershipContribution()
        {
            ContributionName = membership.ContributionName,
            Amount = membership.Amount,
            DateOfContribution = membership.DateOfContribution,
            MemberId = member.Id
        };
    }

    public static Claim ConvertToDto(this ClaimToAdd claim, Member member)
    {
        return new Claim()
        {
            Name = claim.Name,
            Description = claim.Description,
            MemberId = member.Id,
            ClaimType = claim.ClaimType,
            NextOfKinName = claim.NextOfKinName,
            NextOfKinContact = claim.NextOfKinContact
        };
    }
}
