using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces
{
    public interface IMemberRepository
    {
        Task<IEnumerable<Member>> GetMembersAsync(string? filter, int pageNumber, int pageSize);
        Task<Member?> GetMemberByIdAsync(Guid id);
        Task<Member?> RetrieveMember(string firsname, string lastname);
        Task<Member> GetMemberByEmail(string email);
        Task<Guid?> GetMemberIdByDetailsAsync(string? firstName = null, string? lastName = null, string? email = null);
        Task CreateMember(Member member);
        Task UpdateMember(Member member);
        Task<IEnumerable<Member>> GetAllExisitingMembersAsync();
        Task<IEnumerable<MembershipContribution>> GetMemberContributionsByIdAsync(Guid memberId);
        Task<bool> SaveChangesAsync();
        Task<IEnumerable<MembershipContribution>> GetContributionsAsync();
        Task CreateMembership(MembershipContribution membership);
        Task<MembershipContribution?> GetMembershipByIdAsync(Guid id);
        Task CreateClaimAsync(Claim claim);
        Task<Claim?> GetClaimByIdAsync(Guid id);
        Task<IEnumerable<Claim>> GetClaimsAsync();
        Task<IEnumerable<Claim>> GetClaimsByMemberIdAsync(Guid memberId);
        Task MarkContributionAsPaidAsync(Guid guid);
    }
}
