using Microsoft.Extensions.Caching.Memory;
using TogoleseSolidarity.Application.Extensions;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class MemberService(IMemberRepository memberRepository, IMemoryCache memoryCache) : IMemberService
{
    public async Task<(string, DateTime)> CreateMember(Member member)
    {
        return await memberRepository.CreateMember(member);
    }

    public async Task<Member?> GetMemberByIdAsync(Guid id)
    {
        var member = await memberRepository.GetMemberByIdAsync(id);
        return member;
    }

    public async Task<Member?> RetrieveMember(string firstname, string lastname)
    {
        var cacheKey = $"member_{firstname}_{lastname}";
        
        // Always fetch from database to get the latest data
        var memberFromDb = await memberRepository.RetrieveMember(firstname, lastname);
        
        if (memberFromDb is not null)
        {
            // Always update cache with the latest data from database
            // This ensures cache is never outdated
            memoryCache.SetCache(cacheKey, memberFromDb, TimeSpan.FromMinutes(5));
        }
        else
        {
            // Remove from cache if no longer exists in database
            memoryCache.Remove(cacheKey);
        }

        return memberFromDb;
    }
   
    public async Task<IEnumerable<Member?>> GetMembersAsync(string? filter, int pageNumber, int pageSize)
    {
        return await memberRepository.GetMembersAsync(filter, pageNumber, pageSize);
    }

    public async Task UpdateMember(Member member)
    {
        await memberRepository.UpdateMember(member);
    }

    public async Task<IEnumerable<Member?>> GetAllExistingMembersAsync()
    {
        return await memberRepository.GetAllExisitingMembersAsync();
    }

    public async Task<Guid?> CheckExistMemberByDetailsAsync(string firstname, string lastname, string? email = null)
    {
        var cacheKey = $"member_{firstname}_{lastname}";
        
        // Always fetch from database to get the latest data
        var memberId = await memberRepository.GetMemberIdByDetailsAsync(firstname, lastname, email);
        
        if (memberId is not null)
        {
            // Always update cache with the latest data from database
            // This ensures cache is never outdated
            memoryCache.SetCache(cacheKey, memberId, TimeSpan.FromMinutes(5));
        }
        else
        {
            // Remove from cache if no longer exists in database
            memoryCache.Remove(cacheKey);
        }
        
        return memberId;
    }

    public async Task<Member?> GetMemberByEmail(string email)
    {
        var cacheKey = $"member_email_{email}";
        
        // Always fetch from database to get the latest data
        var memberFromDb = await memberRepository.GetMemberByEmail(email);
        
        if (memberFromDb is not null)
        {
            // Always update cache with the latest data from database
            // This ensures cache is never outdated
            memoryCache.SetCache(cacheKey, memberFromDb, TimeSpan.FromMinutes(5));
        }
        else
        {
            // Remove from cache if no longer exists in database
            memoryCache.Remove(cacheKey);
        }

        return memberFromDb;
    }

    public async Task<bool> CheckMemberExists(string email)
    {
        return await memberRepository.CheckMemberExists(email);
    }

    public async Task<int> CountMembersAsync(string? filter)
    {
        return await memberRepository.CountMembersAsync(filter);
    }
}