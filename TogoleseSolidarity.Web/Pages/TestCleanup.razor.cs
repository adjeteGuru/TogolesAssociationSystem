using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class TestCleanupComponent : ComponentBase
{
    [Inject]
    public IMembershipService MembershipService { get; set; } = default!;
    protected string testMemberId = string.Empty;
    protected bool isTesting = false;
    protected string resultMessage = string.Empty;
    protected string alertClass = "alert-info";

    protected async Task RunTestCleanup()
    {
        if (!Guid.TryParse(testMemberId, out var memberId))
        {
            resultMessage = "Invalid Member ID format";
            alertClass = "alert-danger";
            return;
        }

        isTesting = true;
        resultMessage = string.Empty;

        try
        {
            var removedCount = await MembershipService.CleanupUnpaidMembershipsAsync(memberId);

            if (removedCount > 0)
            {
                resultMessage = $"✓ Successfully removed {removedCount} unpaid membership(s)";
                alertClass = "alert-success";
            }
            else
            {
                resultMessage = "ℹ No unpaid memberships found to remove";
                alertClass = "alert-info";
            }
        }
        catch (Exception ex)
        {
            resultMessage = $"✗ Error: {ex.Message}";
            alertClass = "alert-danger";
        }
        finally
        {
            isTesting = false;
        }
    }
}
