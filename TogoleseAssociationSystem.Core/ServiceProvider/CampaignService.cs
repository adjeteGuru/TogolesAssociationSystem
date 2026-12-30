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

            HttpResponseMessage httpResponse = await httpClient.SendAsync(request);

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to create campaign. Status Code: {StatusCode}", httpResponse.StatusCode);
                alertService.ShowAlert(httpResponse.StatusCode == HttpStatusCode.Conflict
                    ? "The campaign could not be created. Check the member's eligibility and existing claims."
                    : "Campaign creation could not be confirmed. Check existing campaigns before retrying.");
                return null;
            }
            //no need to read because endpoint id not return
            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            CampaignReadDto? purposeReadDto = JsonConvert.DeserializeObject<CampaignReadDto>(stringContent);

            if (purposeReadDto == null)
            {
                alertService.ShowAlert("No campaign found");
                return null;
            }

            return purposeReadDto;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating campaign");
            alertService.ShowAlert("Campaign creation could not be confirmed. Check existing campaigns before retrying.");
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

            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{CampaignUri}/opened-campaigns");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("No contribution purpose found.");
                HandleErrorResponse(httpResponse);
                return [];
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            IEnumerable<CampaignReadDto>? data = JsonConvert.DeserializeObject<IEnumerable<CampaignReadDto>>(stringContent);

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

            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{CampaignUri}/opened-campaigns?includeTotals=true");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return new CampaignListResponse { Campaigns = [], TotalContributions = 0 };
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            CampaignListResponse? data = JsonConvert.DeserializeObject<CampaignListResponse>(stringContent);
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

            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{CampaignUri}/{id}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);               
                return null;
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            CampaignReadDto? purposeReadDto = JsonConvert.DeserializeObject<CampaignReadDto>(stringContent);

            if (purposeReadDto == null)
            {
                alertService.ShowAlert("No campaign found");
                return null;
            }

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
            HttpResponseMessage httpResponse = await httpClient.PutAsJsonAsync(requestUri, purpose);

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to update status for campaign with ID: {Id}. Status Code: {StatusCode}", purpose.Id, httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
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

            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{CampaignUri}/unpaid-contributions");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to retrieve unpaid contribution logs. Status Code: {StatusCode}", httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<UnpaidContributionLogDto>();
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            IEnumerable<UnpaidContributionLogDto>? logs = JsonConvert.DeserializeObject<IEnumerable<UnpaidContributionLogDto>>(stringContent);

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
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{CampaignUri}/closed-campaigns");
            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to retrieve closed campaigns. Status Code: {StatusCode}", httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<CampaignReadDto>();
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            IEnumerable<CampaignReadDto>? data = JsonConvert.DeserializeObject<IEnumerable<CampaignReadDto>>(stringContent);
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
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            string requestUri = $"{CampaignUri}/remove-unpaid-log";

            // DELETE with body - need to use SendAsync
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Delete, requestUri)
            {
                Content = JsonContent.Create(unpaidToRemove)
            };

            HttpResponseMessage httpResponse = await httpClient.SendAsync(request);
            
            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to remove unpaid contribution log for Member ID: {MemberId} and Campaign ID: {CampaignId}. Status Code: {StatusCode}", unpaidToRemove.MemberId, unpaidToRemove.CampaignId, httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
            }
            else
            {
                string message = $"Successfully removed unpaid contribution log for Member ID: {unpaidToRemove.MemberId} and Campaign ID: {unpaidToRemove.CampaignId}";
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
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{CampaignUri}/members/{memberId}/available-campaigns");

            if (!httpResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to get available campaigns for member: {MemberId}. Status Code: {StatusCode}", memberId, httpResponse.StatusCode);
                HandleErrorResponse(httpResponse);
                return [];
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            IEnumerable<CampaignReadDto>? campaigns = JsonConvert.DeserializeObject<IEnumerable<CampaignReadDto>>(stringContent);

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
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            // Build query string with pagination and cache-busting parameter if needed
            List<string> queryParams = new List<string>();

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

            string queryString = queryParams.Any() ? "?" + string.Join("&", queryParams) : "";

            using HttpResponseMessage httpResponse = await httpClient.GetAsync($"{CampaignUri}/unpaid-grouped{queryString}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                throw new HttpRequestException("Unable to load unpaid campaign history.", null, httpResponse.StatusCode);
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            List<UnpaidMembersGroupedByCampaignResponse> result = JsonConvert.DeserializeObject<List<UnpaidMembersGroupedByCampaignResponse>>(stringContent)
                ?? throw new JsonSerializationException("Unpaid campaign history response was null.");

            // Extract pagination metadata from headers
            if (httpResponse.Headers.TryGetValues("X-Total-Count", out IEnumerable<string>? totalCountValues) &&
                int.TryParse(totalCountValues.First(), out int totalCount))
            {
                // Store pagination info in each response (or create a wrapper if needed)
                foreach (UnpaidMembersGroupedByCampaignResponse item in result)
                {
                    item.TotalCampaigns = totalCount;
                }
            }

            int currentPage = ReadPageHeader(httpResponse, "X-Page-Number", pageNumber);
            int actualPageSize = ReadPageHeader(httpResponse, "X-Page-Size", pageSize);
            int totalPages = 0;
            bool hasTotalPages = httpResponse.Headers.TryGetValues("X-Total-Pages", out IEnumerable<string>? totalPagesValues) &&
                int.TryParse(totalPagesValues.FirstOrDefault(), out totalPages);
            foreach (UnpaidMembersGroupedByCampaignResponse item in result)
            {
                if (hasTotalPages)
                    item.TotalPages = totalPages;
                item.CurrentPage = currentPage;
                item.PageSize = actualPageSize;
            }
            return result;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Failed to load unpaid campaign history. Status: {StatusCode}", ex.StatusCode);
            alertService.ShowAlert(ex.StatusCode == HttpStatusCode.Unauthorized ? "401 Unauthorized." : "Unable to load unpaid campaign history. Please retry.");
            throw;
        }
        catch (Newtonsoft.Json.JsonException)
        {
            logger.LogWarning("Invalid unpaid campaign history response.");
            alertService.ShowAlert("Unable to load unpaid campaign history. Please retry.");
            throw;
        }
    }

    private static int ReadPageHeader(HttpResponseMessage response, string name, int fallback) =>
        response.Headers.TryGetValues(name, out IEnumerable<string>? values) &&
        int.TryParse(values.FirstOrDefault(), out int value) && value > 0 ? value : fallback;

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
