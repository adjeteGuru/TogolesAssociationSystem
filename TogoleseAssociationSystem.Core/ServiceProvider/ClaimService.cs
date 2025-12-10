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

public class ClaimService(HttpClient httpClient, IAlertService alertService, ILogger<ClaimService> logger, ITokenStore tokenStore) : IClaimService
{

    private const string ClaimUri = "api/v1/claims";

    public async Task<ClaimReadDto> CreateClaimAsync(ClaimToAdd claimToAdd)
    {
        logger.LogInformation("Request received to create claim: {ClaimToAdd}", claimToAdd);

        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            var httpResponse = await httpClient.SendAsync(new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                RequestUri = new Uri($"{ClaimUri}/create-claim", UriKind.Relative),
                Content = JsonContent.Create(claimToAdd)
            });

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var claim = JsonConvert.DeserializeObject<ClaimReadDto>(stringContent);
            if (claim == null)
            {
                alertService.ShowAlert("No claim found");
                return null;
            }
            logger.LogInformation("Successfully created claim with ID: {Id}", claim.MemberId.ToString());
            return claim;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating claim: {ClaimToAdd}", claimToAdd);
            alertService.ShowAlert(ex.Message);
            return default;
        }
    }


    public async Task<ClaimReadDto> GetClaimByIdAsync(Guid id)
    {
        logger.LogInformation("Request received to get claim by ID: {Id}", id);

        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            var httpResponse = await httpClient.GetAsync($"{ClaimUri}/{id}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var claimRead = JsonConvert.DeserializeObject<ClaimReadDto>(stringContent);
            if (claimRead is null)
            {
                alertService.ShowAlert("No claim found");
                return default;
            }
            logger.LogInformation("Successfully retrieved member's claim with ID: {Id}", claimRead.MemberId.ToString());
            return claimRead;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting claim by ID: {Id}", id);
            alertService.ShowAlert(ex.Message);
            return null;
        }
    }

    public async Task<IEnumerable<ClaimReadDto>> GetClaimsAsync()
    {
        logger.LogInformation("Request received to get all claims.");
        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            var httpResponse = await httpClient.GetAsync($"{ClaimUri}/all");
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<ClaimReadDto>();
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var claims = JsonConvert.DeserializeObject<IEnumerable<ClaimReadDto>>(stringContent);
            if (claims is null || !claims.Any())
            {
                alertService.ShowAlert("No claims found");
                return Enumerable.Empty<ClaimReadDto>();
            }
            logger.LogInformation("Successfully retrieved {Count} claims.", claims.Count());
            return claims;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting all claims.");
            alertService.ShowAlert(ex.Message);
            return Enumerable.Empty<ClaimReadDto>();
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
