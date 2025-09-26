using Microsoft.Extensions.Caching.Memory;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class MemberService(IMemberRepository memberRepository, IMemoryCache memoryCache) : IMemberService
{
    public async Task CreateMember(Member member)
    {
        await memberRepository.CreateMember(member);
    }

    public async Task CreateMembership(MembershipContribution membership)
    {
        await memberRepository.CreateMembership(membership);           
    }

    public async Task<IEnumerable<MembershipContribution?>> GetContributionsAsync()
    {
        return await memberRepository.GetContributionsAsync();
    }

    public async Task<Member?> GetMemberByIdAsync(Guid id)
    {
        var cacheKey = $"member_{id}";
        var member = memoryCache.GetCache<Member>(cacheKey);

        if (member is null)
        {
            member = await memberRepository.GetMemberByIdAsync(id);
            if (member is not null)
            {
                memoryCache.SetCache(cacheKey, member, TimeSpan.FromMinutes(5));
            }
        }
        else
        {
            var latestMember = await memberRepository.GetMemberByIdAsync(id);
            if (latestMember is not null &&
                (latestMember.Memberships.Count != member.Memberships.Count || latestMember.Claims.Count != member.Claims.Count))
            {
                member = latestMember;
                memoryCache.SetCache(cacheKey, member, TimeSpan.FromMinutes(5));
            }
        }
        return member;
    }

    public async Task<Member?> RetrieveMember(string firstname, string lastname)
    {
        var cacheKey = $"member_{firstname}_{lastname}";
        var member = memoryCache.GetCache<Member>(cacheKey);
        if (member is null)
        {
            member = await memberRepository.RetrieveMember(firstname, lastname);
            if (member is not null)
            {
                memoryCache.SetCache(cacheKey, member, TimeSpan.FromMinutes(5));
            }
        }

        return member;
    }
   
    public async Task<IEnumerable<Member?>> GetMembersAsync(string? filter, int pageNumber, int pageSize)
    {
        return await memberRepository.GetMembersAsync(filter, pageNumber, pageSize);
    }

    public async Task<MembershipContribution?> GetMembershipByIdAsync(Guid id)
    {
        return await memberRepository.GetMembershipByIdAsync(id);
    }

    public async Task UpdateMember(Member member)
    {
        await memberRepository.UpdateMember(member);
    }

    public async Task<IEnumerable<Member?>> GetAllExisitingMembersAsync()
    {
        return await memberRepository.GetAllExisitingMembersAsync();
    }

    public async Task<Claim?> GetClaimByIdAsync(Guid id)
    {
        return await memberRepository.GetClaimByIdAsync(id);
    }

    public async Task<IEnumerable<Claim?>> GetClaimsAsync()
    {
        return await memberRepository.GetClaimsAsync();
    }

    public async Task CreateClaimAsync(Claim claim)
    {
        await memberRepository.CreateClaimAsync(claim);
    }

    public async Task<IEnumerable<Claim?>> GetClaimsByMemberIdAsync(Guid id)
    {
        return await memberRepository.GetClaimsByMemberIdAsync(id);
    }

    public async Task<Guid?> CheckExistMemberByDetailsAsync(string? firstname = null, string? lastname = null, string? email = null)
    {
        var cacheKey = $"member_{firstname}_{lastname}";
        var memberId = memoryCache.GetCache<Guid?>(cacheKey);
        if (memberId is null)
        {
            memberId = await memberRepository.GetMemberIdByDetailsAsync(firstname, lastname, email);
            if (memberId is not null)
            {
                memoryCache.SetCache(cacheKey, memberId, TimeSpan.FromMinutes(5));
            }
        }
        return memberId;
    }

    public async Task<Member?> GetMemberByEmail(string email)
    {
        var cacheKey = $"member_email_{email}";
        var member = memoryCache.GetCache<Member>(cacheKey);
        if (member is null)
        {
            member = await memberRepository.GetMemberByEmail(email);
            if (member is not null)
            {
                memoryCache.SetCache(cacheKey, member, TimeSpan.FromMinutes(5));
            }
        }
        return member;
    }

    public async Task MarkContributionAsPaidAsync(Guid contributionId)
    {
        await memberRepository.MarkContributionAsPaidAsync(contributionId);
    }
}