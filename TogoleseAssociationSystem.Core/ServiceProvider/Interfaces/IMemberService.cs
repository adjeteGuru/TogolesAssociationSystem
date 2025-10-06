using Microsoft.AspNetCore.JsonPatch;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IMemberService
{
    Task<Guid?> CheckExistingMemberByNameAsync(string firtname, string lastname, string? email = null);
    Task<IEnumerable<MemberRead>> GetMembersAsync(int currentPage, int itemsPerPage, string? filter);
    Task<MemberRead?> GetMemberByIdAsync(Guid id);
    Task<MemberRead> CreateMemberAsync(MemberToAdd memberToAdd);
    Task<MemberRead> UpdateMemberDetails(MemberUpdateDto member);
    // Task<MemberRead> UpdateMemberDetails(MemberUpdateDto member, JsonPatchDocument<MemberUpdateDto> patchDoc);
    Task<IEnumerable<MemberRead>> GetAllExistingMembersAsync();
    Task UpdateContributionStatusAsync(UpdateUnpaidMemberContributionStatusDto updateUnpaidMemberContributionStatusDto);
}
