using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces
{
    public interface IMemberRepository
    {
        Task<IReadOnlyList<Member>> FindNextOfKinAsync(Guid requesterId, string name, CancellationToken cancellationToken, Guid? selectedId = null);
        Task<bool> SetNextOfKinSharingAsync(Guid memberId, bool enabled, CancellationToken cancellationToken);
        Task<IEnumerable<Member>> GetMembersAsync(string? filter, int pageNumber, int pageSize);
        Task<Member?> GetMemberByIdAsync(Guid id);
        Task<Member?> RetrieveMember(string firsname, string lastname);
        Task<Member> GetMemberByEmail(string email);
        Task<Guid?> GetMemberIdByDetailsAsync(string? firstName = null, string? lastName = null, string? email = null);
        Task<(string, DateTime)> CreateMember(Member member);
        Task UpdateMember(Member member);
        Task UpdateMemberWithStatus(Member member);
        Task<IEnumerable<Member>> GetAllExisitingMembersAsync();
        Task<bool> SaveChangesAsync();
        Task<bool> CheckMemberExists(string email);
        Task<int> CountMembersAsync(string? filter);
        Task<IEnumerable<Member?>> GetAllExistingMembersFreshAsync();
    }
}
