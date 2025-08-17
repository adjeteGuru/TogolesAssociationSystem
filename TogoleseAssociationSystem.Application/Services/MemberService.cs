using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Domain.Models;

namespace TogoleseSolidarity.Application.Services;

public class MemberService(IMemberRepository memberRepository) : IMemberService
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
        return await memberRepository.GetMemberByIdAsync(id);
    }

    public async Task<Member?> RetrieveMember(string firsname, string lastname)
    {
        return await memberRepository.RetrieveMember(firsname, lastname);
    }
   
    public async Task<IEnumerable<Member?>> GetMembersAsync(string? filter = null)
    {
        var searchMembers = new List<Member>();

        var members = await memberRepository.GetMembersAsync(filter);
      
        if (members.Any())
        {
            if (!string.IsNullOrEmpty(filter))
            {
                searchMembers = members
               .Where(x => x.LastName.ToLower() == filter.ToLower())
               .ToList();
                return searchMembers;
            }
            searchMembers = members.ToList();
        }

      return searchMembers;
    }

    public async Task<MembershipContribution?> GetMembershipByIdAsync(Guid id)
    {
       return await memberRepository.GetMembershipByIdAsync(id);
    }

    public void UpdateMember(Member member)
    {
        memberRepository.UpdateMember(member);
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

    public Task CreateClaimAsync(Claim claim)
    {
        return memberRepository.CreateClaimAsync(claim);
    }

    public async Task<IEnumerable<Claim?>> GetClaimsByMemberIdAsync(Guid id)
    {
        return await memberRepository.GetClaimsByMemberIdAsync(id);
    }

    public async Task<Guid?> CheckExistMember(string firstname, string lastname)
    {
        return await memberRepository.CheckExistMember(firstname, lastname);
    }

    public async Task<Guid?> CheckExistMemberByDetails(string email, string? firstName = null, string? lastName = null)
    {
        return await memberRepository.CheckExistMemberByDetails(email, firstName, lastName);
    }

    public async Task<Member> GetMemberByEmail(string email)
    {
        return await memberRepository.GetMemberByEmail(email);
    }
}