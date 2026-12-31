using Microsoft.Extensions.Caching.Memory;
using TogoleseSolidarity.Application.Extensions;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class MemberService(IMemberRepository memberRepository, IMemoryCache memoryCache) : IMemberService
{
    public Task<IReadOnlyList<Member>> FindNextOfKinAsync(Guid requesterId, string name, CancellationToken cancellationToken, Guid? selectedId = null)
        => memberRepository.FindNextOfKinAsync(requesterId, name, cancellationToken, selectedId);

    public Task<bool> SetNextOfKinSharingAsync(Guid memberId, bool enabled, CancellationToken cancellationToken)
        => memberRepository.SetNextOfKinSharingAsync(memberId, enabled, cancellationToken);

    public async Task<(string, DateTime)> CreateMember(Member member)
    {
        return await memberRepository.CreateMember(member);
    }

    public async Task<Member?> GetMemberByIdAsync(Guid id)
    {
        Member? member = await memberRepository.GetMemberByIdAsync(id);
        return member;
    }

    public async Task<Member?> RetrieveMember(string firstname, string lastname)
    {
        string cacheKey = $"member_{firstname}_{lastname}";

        // Check cache first
        Member? cachedMember = memoryCache.GetCache<Member?>(cacheKey);
        if (cachedMember is not null)
        {
            return cachedMember;
        }

        // Fetch from database if not in cache
        Member? memberFromDb = await memberRepository.RetrieveMember(firstname, lastname);
        
        if (memberFromDb is not null)
        {
            // Cache the result from database
            memoryCache.SetCache(cacheKey, memberFromDb, TimeSpan.FromMinutes(5));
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

    public async Task UpdateMemberWithStatus(Member member)
    {
        await memberRepository.UpdateMemberWithStatus(member);
    }

    public async Task<IEnumerable<Member?>> GetAllExistingMembersAsync()
    {
        return await memberRepository.GetAllExisitingMembersAsync();
    }

    public async Task<Guid?> CheckExistMemberByDetailsAsync(string firstname, string lastname, string? email = null)
    {
        string cacheKey = $"member_{firstname}_{lastname}";

        // Check cache first
        Guid? cachedMemberId = memoryCache.GetCache<Guid?>(cacheKey);
        if (cachedMemberId is not null)
        {
            return cachedMemberId;
        }

        // Fetch from database if not in cache
        Guid? memberId = await memberRepository.GetMemberIdByDetailsAsync(firstname, lastname, email);
        
        if (memberId is not null)
        {
            // Cache the result from database
            memoryCache.SetCache(cacheKey, memberId, TimeSpan.FromMinutes(5));
        }
        
        return memberId;
    }

    public async Task<Member?> GetMemberByEmail(string email)
    {
        // Authentication and credential recovery must always use current persisted
        // security state. Caching Member entities here can leave stale password hashes
        // and MustChangePassword flags in memory immediately after an admin reset.
        return await memberRepository.GetMemberByEmail(email);
    }

    public async Task<bool> CheckMemberExists(string email)
    {
        return await memberRepository.CheckMemberExists(email);
    }

    public async Task<int> CountMembersAsync(string? filter)
    {
        return await memberRepository.CountMembersAsync(filter);
    }

    public async Task<IEnumerable<Member?>> GetAllExistingMembersFreshAsync()
    {
        return await memberRepository.GetAllExistingMembersFreshAsync();
    }
}