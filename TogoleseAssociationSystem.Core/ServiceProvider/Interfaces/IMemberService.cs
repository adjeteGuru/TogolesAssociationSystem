using System.Net;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IMemberService
{
    Task<NextOfKinContact[]> FindNextOfKinAsync(string name, CancellationToken cancellationToken);
    Task<bool> SetNextOfKinSharingAsync(bool enabled);
    Task<Guid?> CheckExistingMemberByNameAsync(string firtname, string lastname, string? email = null);
    Task<IEnumerable<MemberRead>> GetMembersAsync(int currentPage, int itemsPerPage, string? filter);
    Task<MemberRead?> GetMemberByIdAsync(Guid? id, int pageNumber = 1, int pageSize = 20);
    Task<(MemberRead? Member, HttpStatusCode StatusCode)> GetMemberProfileAsync(Guid id, int pageNumber, int pageSize, CancellationToken cancellationToken);
    Task<MemberRead> CreateMemberAsync(MemberToAdd memberToAdd);
    Task<HttpStatusCode> UpdateMemberDetails(MemberUpdateDto member);
    Task<IEnumerable<MemberRead>> GetAllExistingMembersAsync();
    Task UpdateContributionStatusAsync(UpdateUnpaidMemberContributionStatusDto updateUnpaidMemberContributionStatusDto);
    Task<MemberRead?> CheckExistingMemberByEmailAsync(string email);
    Task<AdminTemporaryPasswordResetResponse?> IssueTemporaryPasswordResetAsync(Guid memberId);
    Task<(bool isComplete, MemberRead? member)> IsMemberRegistrationComplete(Guid? memberId);
    Task<CampaignMembersResponse> GetCampaignMembersAsync(
        Guid campaignId, 
        int paidPageNumber = 1, 
        int paidPageSize = 20, 
        int unpaidPageNumber = 1, 
        int unpaidPageSize = 20,
        bool bypassCache = false);
    int LastTotalCount { get; }
}
