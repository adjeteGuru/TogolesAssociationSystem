namespace TogoleseSolidarity.Application.Services;

/// <summary>Provides the contact details recorded for a death campaign.</summary>
public interface IDeathCampaignContactService
{
    Task<DeathCampaignContactResponse?> GetAsync(Guid campaignId, CancellationToken cancellationToken);
    Task<DeathMemberDeletionResult> DeleteMemberAsync(Guid campaignId, Guid actorId, CancellationToken cancellationToken);
}

/// <summary>Outcome of an administrator's deceased-member deletion request.</summary>
public enum DeathMemberDeletionResult
{
    Deleted,
    NotFound,
    CampaignNotClosed,
    MemberActive,
    Forbidden
}

/// <summary>Contact information for an administrator handling a death campaign.</summary>
public sealed record DeathCampaignContactResponse(
    string CampaignName,
    string? MemberFirstName,
    string? MemberLastName,
    string? NextOfKinName,
    string? NextOfKinContact,
    bool CampaignClosed);
