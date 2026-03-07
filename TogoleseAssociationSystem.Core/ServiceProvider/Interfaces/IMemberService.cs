using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IMemberService
{
    Task<Guid?> CheckExistingMemberByNameAsync(string firtname, string lastname, string? email = null);
    Task<IEnumerable<MemberRead>> GetMembersAsync(int currentPage, int itemsPerPage, string? filter);
    Task<MemberRead?> GetMemberByIdAsync(Guid? id);
    Task<MemberRead> CreateMemberAsync(MemberToAdd memberToAdd);
    Task UpdateMemberDetails(MemberUpdateDto member);
    Task<IEnumerable<MemberRead>> GetAllExistingMembersAsync();
    Task UpdateContributionStatusAsync(UpdateUnpaidMemberContributionStatusDto updateUnpaidMemberContributionStatusDto);
    Task<MemberRead?> CheckExistingMemberByEmailAsync(string email);
    Task<(bool isComplete, MemberRead member)> IsMemberRegistrationComplete(Guid? memberId);
    Task<CampaignMembersResponse> GetCampaignMembersAsync(Guid campaignId);
    int LastTotalCount { get; }
}
