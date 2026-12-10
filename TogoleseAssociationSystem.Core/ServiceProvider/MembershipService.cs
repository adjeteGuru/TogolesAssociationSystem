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
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            // Use the webhook endpoint used in some environments/tests
            HttpResponseMessage httpResponse = await httpClient.PostAsJsonAsync($"{MembershipUri}/create-webhook", contributionToUpdate);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error confirming membership payment for contribution ID: {ContributionId}", contributionToUpdate.Id);
            alertService.ShowAlert("An error occurred while confirming the payment.");
        }
    }

    public async Task<ContributionReadDto> CreateMembershipAsync(ContributionToAdd contributionToAdd)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            HttpResponseMessage httpResponse = await httpClient.PostAsJsonAsync($"{MembershipUri}/create-membership", contributionToAdd);
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return new ContributionReadDto();
            }
            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            ContributionReadDto? membership = JsonConvert.DeserializeObject<ContributionReadDto>(stringContent);

            if (membership == null)
            {
                alertService.ShowAlert("No member found");
                return new ContributionReadDto();
            }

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
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            HttpResponseMessage httpResponse = await httpClient.PostAsync($"{MembershipUri}/{memberId}/cleanup-unpaid-memberships", null);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return 0;
            }

            string content = await httpResponse.Content.ReadAsStringAsync();
            dynamic? result = JsonConvert.DeserializeObject<dynamic>(content);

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
        else if (httpResponse.StatusCode == HttpStatusCode.Unauthorized)
        {
            alertService.ShowAlert("401 Unauthorized.");
        }
        else if (httpResponse.StatusCode == HttpStatusCode.Forbidden)
        {
            alertService.ShowAlert("403 Forbidden.");
        }
        else if (httpResponse.StatusCode == HttpStatusCode.NotFound)
        {
            alertService.ShowAlert("404 Not Found.");
        }
        else if (httpResponse.StatusCode == HttpStatusCode.InternalServerError)
        {
            alertService.ShowAlert("500 Internal Server Error.");
        }
        else
        {
            alertService.ShowAlert($"Error: {httpResponse.ReasonPhrase}");
        }
    }
}
