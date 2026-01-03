using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Core.ServiceProvider;

public class MembershipService(HttpClient httpClient, IAlertService alertService, ILogger<MembershipService> logger, ITokenStore tokenStore) : IMembershipService
{
    private const string MembershipUri = "api/v1/memberships";

    public async Task ConfirmMembershipPaymentAsync(ContributionToUpdate contributionToUpdate)
    {
        logger.LogInformation("Request received to confirm membership payment for contribution ID: {ContributionId}", contributionToUpdate.Id);
        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.PostAsJsonAsync($"{MembershipUri}/create-webhook", contributionToUpdate);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return;
            }

            logger.LogInformation("Successfully confirmed membership payment for contribution ID: {ContributionId}", contributionToUpdate.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error confirming membership payment for contribution ID: {ContributionId}", contributionToUpdate.Id);
            alertService.ShowAlert("An error occurred while confirming the payment.");
        }
    }

    public async Task<ContributionReadDto> CreateMembershipAsync(ContributionToAdd contributionToAdd)
    {
        logger.LogInformation("Request received to create membership contribution: {ContributionToAdd}", contributionToAdd);

        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            var httpResponse = await httpClient.PostAsJsonAsync($"{MembershipUri}/create-membership", contributionToAdd);
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return new ContributionReadDto();
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var membership = JsonConvert.DeserializeObject<ContributionReadDto>(stringContent);

            if (membership == null)
            {
                alertService.ShowAlert("No member found");
            }
            logger.LogInformation("Successfully created membership contribution with ID: {Id}", membership.MemberId.ToString());
            return membership;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error creating membership contribution: {ContributionToAdd}", contributionToAdd);
            alertService.ShowAlert(e.Message);
            return new ContributionReadDto();
        }
    }

    public async Task<int> CleanupUnpaidMembershipsAsync(Guid memberId)
    {
        logger.LogInformation("Request to cleanup unpaid memberships for member: {MemberId}", memberId);
        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.PostAsync($"{MembershipUri}/{memberId}/cleanup-unpaid-memberships", null);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return 0;
            }

            var content = await httpResponse.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<dynamic>(content);

            return result?.removedCount ?? 0;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error cleaning up unpaid memberships for member: {MemberId}", memberId);
            return 0;
        }
    }

    private void HandleErrorResponse(HttpResponseMessage httpResponse)
    {
        if (httpResponse.StatusCode == HttpStatusCode.BadRequest)
        {
            alertService.ShowAlert("Bad request.");
        }
        if (httpResponse.StatusCode == HttpStatusCode.Unauthorized)
        {
            alertService.ShowAlert("401 Unauthorized.");
        }
        if (httpResponse.StatusCode == HttpStatusCode.Forbidden)
        {
            alertService.ShowAlert("403 Forbidden.");
        }
        if (httpResponse.StatusCode == HttpStatusCode.NotFound)
        {
            alertService.ShowAlert("404 Not Found.");
        }
        if (httpResponse.StatusCode == HttpStatusCode.InternalServerError)
        {
            alertService.ShowAlert("500 Internal Server Error.");
        }
        else
        {
            alertService.ShowAlert($"Error: {httpResponse.ReasonPhrase}");
        }
    }
}
