using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Core.ServiceProvider;

public class CampaignService(
    HttpClient httpClient,
    ILogger<CampaignService> logger,
    IAccessTokenProvider tokenProvider,
    IAlertService alertService) : ICampaignService
{
    private readonly string PurposeUri = "api/v1/campaigns";

    //
    //public async Task<ContributionPurposeReadDto> CreateAsync(ContributionPurposeToAddDto dto)
    //{
    //    var response = await _httpClient.PostAsJsonAsync("api/campaigns", dto);
    //    // Throw if not successful so callers can catch
    //    response.EnsureSuccessStatusCode();

    //    var created = await response.Content.ReadFromJsonAsync<ContributionPurposeReadDto>();
    //    if (created == null)
    //        throw new InvalidOperationException("API returned an empty response when creating campaign.");

    //    return created;
    //}

    //
    public async Task<ContributionPurposeReadDto> CreateAsync(ContributionPurposeToAddDto dto)
    {
        logger.LogInformation("Request received to create campaign: {CampaignToAdd}", dto);

        try
        {
            var tokenResult = await tokenProvider.RequestAccessToken();
            if (tokenResult.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"{PurposeUri}/create-campaign", UriKind.Relative))
            {
                Content = JsonContent.Create(dto)
            };

            var httpResponse = await httpClient.SendAsync(request);

            if (!httpResponse.IsSuccessStatusCode)
            {
               // HandleErrorResponse(httpResponse);
                logger.LogWarning("Failed to create campaign. Status Code: {StatusCode}", httpResponse.StatusCode);
                alertService.ShowAlert("Campaign with the same name already exist.");
                return null;
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var purposeReadDto = JsonConvert.DeserializeObject<ContributionPurposeReadDto>(stringContent);

            if (purposeReadDto == null)
            {
                alertService.ShowAlert("No campaign found");
                return null;
            }

            logger.LogInformation("Successfully created campaign with ID: {Id}", purposeReadDto.Id);
            return purposeReadDto;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating campaign");
            alertService.ShowAlert(ex.Message);
            return null;
        }
    }

    public async Task<IEnumerable<ContributionPurposeReadDto>> GetAllOpenedCampaignsAsync()
    {
        try
        {
            var tokenResult = await tokenProvider.RequestAccessToken();
            if (tokenResult.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var httpResponse = await httpClient.GetAsync($"{PurposeUri}/opened-campaigns");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogInformation("No contribution purpose found.");
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<ContributionPurposeReadDto>();
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<IEnumerable<ContributionPurposeReadDto>>(stringContent);
            logger.LogInformation("Contribution purposes successfully found.");
            return data ?? Enumerable.Empty<ContributionPurposeReadDto>();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving opened campaigns.");
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task<ContributionPurposeReadDto> GetCampaignByIdAsync(Guid id)
    {
        try
        {
            var tokenResult = await tokenProvider.RequestAccessToken();
            if (tokenResult.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var httpResponse = await httpClient.GetAsync($"{PurposeUri}/{id}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                logger.LogWarning("Failed to retrieve campaign with ID: {Id}. Status Code: {StatusCode}", id, httpResponse.StatusCode);
                return null;
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var purposeReadDto = JsonConvert.DeserializeObject<ContributionPurposeReadDto>(stringContent);

            if (purposeReadDto == null)
            {
                alertService.ShowAlert("No campaign found");
                return null;
            }

            logger.LogInformation("Successfully found campaign with ID: {Id}", purposeReadDto.Id);
            return purposeReadDto;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving campaign with ID: {Id}", id);
            alertService.ShowAlert(ex.Message);
            return null;
        }
    }

    public async Task CloseCampaignAsync(ContributionPurposeToUpdateDto purpose)
    {
        try
        {
            var tokenResult = await tokenProvider.RequestAccessToken();
            if (tokenResult.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var requestUri = $"{PurposeUri}/{purpose.Id}";
            var httpResponse = await httpClient.PutAsJsonAsync(requestUri, purpose);

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to update status for campaign with ID: {Id}. Status Code: {StatusCode}", purpose.Id, httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);               
            }
            else
            {
                logger.LogInformation("Successfully updated status for campaign with ID: {Id}", purpose.Id);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating status for campaign with ID: {Id}", purpose.Id);
            alertService.ShowAlert(ex.Message);
        }
    }

    public async Task<IEnumerable<UnpaidContributionLogDto>> FetchUnpaidContributionLogsAsync()
    {
        try
        {
            var tokenResult = await tokenProvider.RequestAccessToken();
            if (tokenResult.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var httpResponse = await httpClient.GetAsync($"{PurposeUri}/unpaid-contributions");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to retrieve unpaid contribution logs. Status Code: {StatusCode}", httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<UnpaidContributionLogDto>();
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var logs = JsonConvert.DeserializeObject<IEnumerable<UnpaidContributionLogDto>>(stringContent);
            logger.LogInformation("Successfully retrieved unpaid contribution logs.");
            return logs ?? Enumerable.Empty<UnpaidContributionLogDto>();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching unpaid contribution logs");
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task<IEnumerable<ContributionPurposeReadDto>> GetAllClosedCampaignsAsync()
    {
        try
        {
            var tokenResult = await tokenProvider.RequestAccessToken();
            if (tokenResult.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var httpResponse = await httpClient.GetAsync($"{PurposeUri}/closed-campaigns");
            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to retrieve closed campaigns. Status Code: {StatusCode}", httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<ContributionPurposeReadDto>();
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<IEnumerable<ContributionPurposeReadDto>>(stringContent);
            logger.LogInformation("Successfully retrieved closed campaigns.");
            return data ?? Enumerable.Empty<ContributionPurposeReadDto>();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving closed campaigns.");
            alertService.ShowAlert(ex.Message);
            return [];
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

    public async Task RemoveUnpaidContributionLogAsync(UnpaidToRemoveDto unpaidToRemove)
    {
       var token = await tokenProvider.RequestAccessToken();
         if (token.TryGetToken(out var accessToken))
         {
              httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
        }
         var requestUri = $"{PurposeUri}/remove-unpaid-log";
            var httpResponse = await httpClient.PostAsJsonAsync(requestUri, unpaidToRemove);
            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to remove unpaid contribution log for Member ID: {MemberId} and Campaign ID: {CampaignId}. Status Code: {StatusCode}", unpaidToRemove.MemberId, unpaidToRemove.ContributionPurposeId, httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
            }
            else
            {
                logger.LogInformation("Successfully removed unpaid contribution log for Member ID: {MemberId} and Campaign ID: {CampaignId}", unpaidToRemove.MemberId, unpaidToRemove.ContributionPurposeId);
        }


    }

    //public async Task<ContributionPurposeReadDto?> GetByNamesAsync(string purposeName, string? fullName)
    //{
    //    logger.LogInformation("Request received to get campaign by names: PurposeName={PurposeName}, FullName={FullName}", purposeName, fullName);
    //    try
    //    {
    //        var token = await tokenProvider.RequestAccessToken();
    //        if (token.TryGetToken(out var accessToken))
    //        {
    //            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
    //        }

    //        var response = await httpClient.GetAsync($"{PurposeUri}/by-names?purposeName={purposeName}&fullName={fullName}");
    //        if (!response.IsSuccessStatusCode)
    //        {
    //            logger.LogWarning("Failed to retrieve campaign by names. Status Code: {StatusCode}", response.StatusCode);
    //            return null;
    //        }

    //        var content = await response.Content.ReadAsStringAsync();
    //        return JsonConvert.DeserializeObject<ContributionPurposeReadDto>(content);
    //    }
    //    catch (Exception ex)
    //    {
    //        logger.LogError(ex, "Error retrieving campaign by names.");
    //        alertService.ShowAlert(ex.Message);
    //        return null;
    //    }
    //}
}
