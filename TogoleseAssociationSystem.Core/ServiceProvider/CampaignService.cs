using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Core.ServiceProvider;

public class CampaignService(
    HttpClient httpClient,
    ILogger<CampaignService> logger,
    ITokenStore tokenStore,
    IAlertService alertService) : ICampaignService
{
    private readonly string CampaignUri = "api/v1/campaigns";

    public async Task<CampaignReadDto> CreateAsync(CampaignToAddDto dto)
    {
        logger.LogInformation("Request received to create campaign: {CampaignToAdd}", dto);

        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, new Uri($"{CampaignUri}/create-campaign", UriKind.Relative))
            {
                Content = JsonContent.Create(dto)
            };

            var httpResponse = await httpClient.SendAsync(request);

            if (!httpResponse.IsSuccessStatusCode)
            {
                // HandleErrorResponse(httpResponse);
                logger.LogWarning("Failed to create campaign. Status Code: {StatusCode}", httpResponse.StatusCode);
                alertService.ShowAlert("A campaign with the same claim type already exists.");
                return null;
            }
            //no need to read because endpoint id not return
            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            var purposeReadDto = JsonConvert.DeserializeObject<CampaignReadDto>(stringContent);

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

    public async Task<IEnumerable<CampaignReadDto>> GetAllOpenedCampaignsAsync()
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.GetAsync($"{CampaignUri}/opened-campaigns");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogInformation("No contribution purpose found.");
                HandleErrorResponse(httpResponse);
                return [];
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<IEnumerable<CampaignReadDto>>(stringContent);
            logger.LogInformation("Contribution purposes successfully found.");
            return data ?? [];
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving opened campaigns.");
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task<CampaignListResponse> GetAllOpenedCampaignsWithTotalsAsync()
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.GetAsync($"{CampaignUri}/opened-campaigns?includeTotals=true");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogInformation("No campaigns found with totals.");
                HandleErrorResponse(httpResponse);
                return new CampaignListResponse { Campaigns = [], TotalContributions = 0 };
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<CampaignListResponse>(stringContent);
            logger.LogInformation("Successfully retrieved campaigns with total contributions: {Total}", data?.TotalContributions ?? 0);
            return data ?? new CampaignListResponse { Campaigns = [], TotalContributions = 0 };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving opened campaigns with totals.");
            alertService.ShowAlert(ex.Message);
            return new CampaignListResponse { Campaigns = [], TotalContributions = 0 };
        }
    }

    public async Task<CampaignReadDto> GetCampaignByIdAsync(Guid id)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.GetAsync($"{CampaignUri}/{id}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                logger.LogWarning("Failed to retrieve campaign with ID: {Id}. Status Code: {StatusCode}", id, httpResponse.StatusCode);
                return null;
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            var purposeReadDto = JsonConvert.DeserializeObject<CampaignReadDto>(stringContent);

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

    public async Task CloseCampaignAsync(CampaignToUpdateDto purpose)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            string requestUri = $"{CampaignUri}/{purpose.Id}";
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
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.GetAsync($"{CampaignUri}/unpaid-contributions");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to retrieve unpaid contribution logs. Status Code: {StatusCode}", httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<UnpaidContributionLogDto>();
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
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

    public async Task<IEnumerable<CampaignReadDto>> GetAllClosedCampaignsAsync()
    {
        logger.LogInformation("Request received to retrieve all closed campaigns.");
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.GetAsync($"{CampaignUri}/closed-campaigns");
            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to retrieve closed campaigns. Status Code: {StatusCode}", httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<CampaignReadDto>();
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<IEnumerable<CampaignReadDto>>(stringContent);
            logger.LogInformation("Successfully retrieved closed campaigns.");
            return data ?? Enumerable.Empty<CampaignReadDto>();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving closed campaigns.");
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task RemoveUnpaidContributionLogAsync(UnpaidToRemoveDto unpaidToRemove)
    {
        logger.LogInformation("Request received to remove unpaid contribution log for Member ID: {MemberId} and Campaign ID: {CampaignId}", unpaidToRemove.MemberId, unpaidToRemove.CampaignId);
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            string requestUri = $"{CampaignUri}/remove-unpaid-log";

            var httpResponse = await httpClient.PostAsJsonAsync(requestUri, unpaidToRemove);
            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to remove unpaid contribution log for Member ID: {MemberId} and Campaign ID: {CampaignId}. Status Code: {StatusCode}", unpaidToRemove.MemberId, unpaidToRemove.CampaignId, httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
            }
            else
            {
                string message = $"Successfully removed unpaid contribution log for Member ID: {unpaidToRemove.MemberId} and Campaign ID: {unpaidToRemove.CampaignId}";
                logger.LogInformation(message);
                alertService.ShowAlert(message);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing unpaid contribution log.");
            alertService.ShowAlert(ex.Message);
            throw;
        }

    }

    public async Task<IEnumerable<CampaignReadDto>> GetAvailableCampaignsForMemberAsync(Guid memberId)
    {
        logger.LogInformation("Request received to get available campaigns for member: {MemberId}", memberId);
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.GetAsync($"{CampaignUri}/members/{memberId}/available-campaigns");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to get available campaigns for member: {MemberId}. Status Code: {StatusCode}", memberId, httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return [];
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            var campaigns = JsonConvert.DeserializeObject<IEnumerable<CampaignReadDto>>(stringContent);

            logger.LogInformation("Successfully retrieved {Count} available campaigns for member: {MemberId}", 
                campaigns?.Count() ?? 0, memberId);
            return campaigns ?? [];
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting available campaigns for member: {MemberId}", memberId);
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task<IEnumerable<UnpaidMembersGroupedByCampaignResponse>> GetUnpaidMembersGroupedByCampaignAsync(
        string? searchLastName = null, 
        bool bypassCache = false, 
        int pageNumber = 1, 
        int pageSize = 20)
    {
        logger.LogInformation("Request received to get unpaid members grouped by campaign with filter: {SearchLastName}, bypassCache: {BypassCache}, page: {Page}/{Size}", 
            searchLastName, bypassCache, pageNumber, pageSize);
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            // Build query string with pagination and cache-busting parameter if needed
            var queryParams = new List<string>();

            if (!string.IsNullOrWhiteSpace(searchLastName))
            {
                queryParams.Add($"searchLastName={Uri.EscapeDataString(searchLastName)}");
            }

            // Add pagination parameters
            queryParams.Add($"pageNumber={pageNumber}");
            queryParams.Add($"pageSize={pageSize}");

            if (bypassCache)
            {
                // Add timestamp to bust cache
                queryParams.Add($"_t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");
            }

            var queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            var httpResponse = await httpClient.GetAsync($"{CampaignUri}/unpaid-grouped{queryString}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to get unpaid members grouped by campaign. Status Code: {StatusCode}", httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return [];
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            var result = JsonConvert.DeserializeObject<List<UnpaidMembersGroupedByCampaignResponse>>(stringContent);

            if (result != null)
            {
                // Extract pagination metadata from headers
                if (httpResponse.Headers.TryGetValues("X-Total-Count", out var totalCountValues) &&
                    int.TryParse(totalCountValues.First(), out var totalCount))
                {
                    // Store pagination info in each response (or create a wrapper if needed)
                    foreach (var item in result)
                    {
                        item.TotalCampaigns = totalCount;
                    }
                }

                if (httpResponse.Headers.TryGetValues("X-Total-Pages", out var totalPagesValues) &&
                    int.TryParse(totalPagesValues.First(), out var totalPages))
                {
                    foreach (var item in result)
                    {
                        item.TotalPages = totalPages;
                        item.CurrentPage = pageNumber;
                        item.PageSize = pageSize;
                    }
                }
            }

            logger.LogInformation("Successfully retrieved {Count} campaign groups with unpaid members (page {Page})", result?.Count ?? 0, pageNumber);
            return result ?? [];
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting unpaid members grouped by campaign");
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
}
