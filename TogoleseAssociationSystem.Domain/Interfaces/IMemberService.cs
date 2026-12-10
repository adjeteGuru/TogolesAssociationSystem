using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMemberService
{
    Task<IEnumerable<Member?>> GetMembersAsync(string? filter, int pageNumber, int pageSize);
    Task<Member?> GetMemberByIdAsync(Guid id);
    Task<Member?> RetrieveMember(string firstname, string lastname);
    Task UpdateMember(Member member);
    Task UpdateMemberWithStatus(Member member);
    Task<IEnumerable<Member?>> GetAllExistingMembersAsync();
    Task<(string, DateTime)> CreateMember(Member member);
    Task<Guid?> CheckExistMemberByDetailsAsync(string? firstname = null, string? lastname = null, string? email = null);
    Task<Member?> GetMemberByEmail(string email);
    Task<bool> CheckMemberExists(string email);
    Task<int> CountMembersAsync(string? filter);
    Task<IEnumerable<Member?>> GetAllExistingMembersFreshAsync();
}
