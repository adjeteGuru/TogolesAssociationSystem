using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMemberService
{
    Task<IEnumerable<Member?>> GetMembersAsync(string? filter, int pageNumber, int pageSize);
    Task<Member?> GetMemberByIdAsync(Guid id);
    Task<MembershipContribution?> GetMembershipByIdAsync(Guid id);
    Task<Member?> RetrieveMember(string firsname, string lastname);
    Task<IEnumerable<MembershipContribution?>> GetContributionsAsync();
    Task CreateClaimAsync(Claim claim);
    Task UpdateMember(Member member);
    Task CreateMembership(MembershipContribution membership);
    Task<IEnumerable<Member?>> GetAllExisitingMembersAsync();
    Task<Claim?> GetClaimByIdAsync(Guid id);
    Task<IEnumerable<Claim?>> GetClaimsAsync();
    Task CreateMember(Member member);
    Task<IEnumerable<Claim?>> GetClaimsByMemberIdAsync(Guid id);
    Task<Guid?> CheckExistMemberByDetailsAsync(string? firstname = null, string? lastname = null, string? email = null);
    Task<Member?> GetMemberByEmail(string email);
    Task MarkContributionAsPaidAsync(Guid guid);
}
