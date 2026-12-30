using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public sealed class DeathCampaignContactService(AppDbContext db) : IDeathCampaignContactService
{
    public Task<DeathCampaignContactResponse?> GetAsync(Guid campaignId, CancellationToken cancellationToken)
    {
        return (from campaign in db.Campaigns.AsNoTracking()
                join claim in db.Claims.AsNoTracking() on campaign.Id equals claim.Id
                join member in db.Members.AsNoTracking() on claim.MemberId equals member.Id
                where campaign.Id == campaignId
                    && campaign.ClaimType == ClaimType.Death
                    && claim.ClaimType == ClaimType.Death
                    && !member.IsActive
                select new DeathCampaignContactResponse(
                    campaign.CampaignName,
                    member.FirstName,
                    member.LastName,
                    claim.NextOfKinName,
                    claim.NextOfKinContact,
                    campaign.Status == Status.Closed))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<DeathMemberDeletionResult> DeleteMemberAsync(Guid campaignId, Guid actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await AdministratorGuard.AcquireAsync(db);
        if (!await db.Members.AsNoTracking().AnyAsync(m => m.Id == actorId && m.IsActive && m.IsAdmin, cancellationToken))
            return DeathMemberDeletionResult.Forbidden;

        var target = await (from campaign in db.Campaigns
                            join claim in db.Claims on campaign.Id equals claim.Id
                            join member in db.Members on claim.MemberId equals member.Id
                            where campaign.Id == campaignId
                                && campaign.ClaimType == ClaimType.Death
                                && claim.ClaimType == ClaimType.Death
                            select new { campaign, member })
            .SingleOrDefaultAsync(cancellationToken);
        if (target is null) return DeathMemberDeletionResult.NotFound;
        if (target.campaign.Status != Status.Closed) return DeathMemberDeletionResult.CampaignNotClosed;
        if (target.member.IsActive) return DeathMemberDeletionResult.MemberActive;

        Guid memberId = target.member.Id;
        List<Claim> claims = await db.Claims.Where(c => c.MemberId == memberId).ToListAsync(cancellationToken);
        List<Guid> claimIds = claims.Select(c => c.Id).ToList();
        List<Campaign> campaigns = await db.Campaigns.Where(c => claimIds.Contains(c.Id)).ToListAsync(cancellationToken);
        if (campaigns.Any(c => c.ClaimType == ClaimType.Death && c.Status != Status.Closed))
            return DeathMemberDeletionResult.CampaignNotClosed;

        foreach (Campaign campaign in campaigns)
            campaign.BeneficiaryName = target.member.FullName;

        Guid archivedContributorId = Guid.NewGuid();
        List<Contribution> contributions = await db.Contributions.Where(c => c.MemberId == memberId).ToListAsync(cancellationToken);
        foreach (Contribution contribution in contributions)
        {
            contribution.MemberId = null;
            contribution.ArchivedContributorId = archivedContributorId;
            contribution.ArchivedFirstName = target.member.FirstName;
            contribution.ArchivedLastName = target.member.LastName;
        }

        db.Claims.RemoveRange(claims);
        db.RefreshTokens.RemoveRange(await db.RefreshTokens.Where(t => t.UserId == memberId).ToListAsync(cancellationToken));
        db.UnpaidContributionLogs.RemoveRange(await db.UnpaidContributionLogs.Where(l => l.MemberId == memberId).ToListAsync(cancellationToken));
        await db.SaveChangesAsync(cancellationToken);

        db.Members.Remove(target.member);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return DeathMemberDeletionResult.Deleted;
    }
}
