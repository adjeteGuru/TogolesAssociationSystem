using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Core.ServiceProvider;

public class MemberService : IMemberService
{
    private const string MemberUri = "api/v1/members";

    private readonly HttpClient httpClient;
    private readonly IAlertService alertService;
    private readonly ILogger<MemberService> logger;
    private readonly ITokenStore tokenStore;
    private readonly CustomAuthStateProvider authStateProvider;
    private readonly IRegistrationTokenStore registrationTokenStore;
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };
    public int LastTotalCount { get; private set; } = 0;

    public MemberService(
        HttpClient httpClient,
        IAlertService alertService,
        ILogger<MemberService> logger,
        ITokenStore tokenStore,
        CustomAuthStateProvider authStateProvider,
        IRegistrationTokenStore registrationTokenStore)
    {
        this.httpClient = httpClient;
        this.alertService = alertService;
        this.logger = logger;
        this.tokenStore = tokenStore;
        this.authStateProvider = authStateProvider;
        this.registrationTokenStore = registrationTokenStore;
    }

    public async Task<Guid?> CheckExistingMemberByNameAsync(string firstname, string lastname, string? email = null)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                // fallback to registration token (limited-scope)
                string? regToken = registrationTokenStore.RegistrationToken;
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }

            string uri = $"{MemberUri}/name?firstname={firstname}&lastname={lastname}";
            if (email is not null)
            {
                uri += $"&email={email}";
            }

            HttpResponseMessage httpResponse = await httpClient.GetAsync(uri);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            Guid? memberId = JsonConvert.DeserializeObject<Guid?>(stringContent);

            if (memberId is not null)
                return memberId;

            alertService.ShowAlert("No member found");
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking existing member by name: {Name}", $"{firstname} {lastname}");
            alertService.ShowAlert(ex.Message);
            return default;
        }
    }

    public async Task<MemberRead?> GetMemberByIdAsync(Guid? id, int pageNumber = 1, int pageSize = 20)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                // fallback to registration token (limited-scope)
                string? regToken = registrationTokenStore.RegistrationToken;
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }

            // Use new query parameters for optimized API call with pagination
            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{MemberUri}/{id}?excludeZeroAmounts=true&includeTotals=true&pageNumber={pageNumber}&pageSize={pageSize}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            MemberRead? memberRead = JsonConvert.DeserializeObject<MemberRead>(stringContent);
            if (memberRead == null)
            {
                alertService.ShowAlert("No member found");
                return default;
            }

            // Extract pagination info from headers
            if (httpResponse.Headers.TryGetValues("X-Total-Count", out IEnumerable<string>? totalCountValues) &&
                int.TryParse(totalCountValues.First(), out int totalCount))
            {
                memberRead.TotalContributionsCount = totalCount;
            }

            if (httpResponse.Headers.TryGetValues("X-Total-Pages", out IEnumerable<string>? totalPagesValues) &&
                int.TryParse(totalPagesValues.First(), out int totalPages))
            {
                memberRead.TotalPages = totalPages;
            }

            memberRead.CurrentPage = ReadPageHeader(httpResponse, "X-Page-Number", pageNumber);
            memberRead.PageSize = ReadPageHeader(httpResponse, "X-Page-Size", pageSize);
            return memberRead;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting member by ID: {Id}", id);
            alertService.ShowAlert(ex.Message);
            return default;
        }
    }

    public async Task<AdminTemporaryPasswordResetResponse?> IssueTemporaryPasswordResetAsync(Guid memberId)
    {
        string? accessToken = tokenStore.AccessToken;
        if (string.IsNullOrWhiteSpace(accessToken)) return null;

        using HttpRequestMessage request = new(HttpMethod.Post, $"api/authentication/admin-reset-password/{memberId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using HttpResponseMessage response = await httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            HandleErrorResponse(response);
            return null;
        }

        return await response.Content.ReadFromJsonAsync<AdminTemporaryPasswordResetResponse>(_jsonOptions);
    }

    public async Task<IEnumerable<MemberRead>> GetMembersAsync(int currentPage, int itemsPerPage, string? filter = null)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;

            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                string? regToken = registrationTokenStore.RegistrationToken;
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }

            List<string> queryParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(filter))
            {
                queryParts.Add($"filter={Uri.EscapeDataString(filter)}");
            }
            queryParts.Add($"currentPage={currentPage}");
            queryParts.Add($"itemsPerPage={itemsPerPage}");
            string uri = $"{MemberUri}?{string.Join('&', queryParts)}";

            HttpResponseMessage httpResponse = await httpClient.GetAsync(uri);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                LastTotalCount = 0;
                return Enumerable.Empty<MemberRead>();
            }

            // Read total count header if present
            LastTotalCount = 0;
            if (httpResponse.Headers.TryGetValues("X-Total-Count", out IEnumerable<string>? headerValues))
            {
                string? header = headerValues.FirstOrDefault();
                if (!string.IsNullOrEmpty(header) && int.TryParse(header, out int parsed))
                {
                    LastTotalCount = parsed;
                }
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            IEnumerable<MemberRead>? paginatedMembers = JsonConvert.DeserializeObject<IEnumerable<MemberRead>>(stringContent);

            if (paginatedMembers is null || !paginatedMembers.Any())
            {
                logger.LogWarning("No members found for the given filter and pagination.");
                return Enumerable.Empty<MemberRead>();
            }
            return paginatedMembers;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting members with filter: {Filter}, currentPage: {CurrentPage}, itemsPerPage: {ItemsPerPage}", filter, currentPage, itemsPerPage);
            alertService.ShowAlert(ex.Message);
            LastTotalCount = 0;
            return Enumerable.Empty<MemberRead>();
        }
    }

    public async Task<MemberRead> CreateMemberAsync(MemberToAdd memberToAdd)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;

            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                string? regToken = registrationTokenStore.RegistrationToken;
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }

            HttpResponseMessage httpResponse = await httpClient.PostAsJsonAsync($"{MemberUri}/create-member", memberToAdd);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return new MemberRead();
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            MemberRead? member = JsonConvert.DeserializeObject<MemberRead>(stringContent);
            if (member is null)
            {
                string message = "No member found in the response.";
                logger.LogWarning(message);
                alertService.ShowAlert(message);
                return new MemberRead();
            }
            alertService.ShowAlert($"Successfully created member: {member.FullName}");
            return member;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating member: {MemberToAdd}", memberToAdd);
            alertService.ShowAlert(ex.Message);
            return new MemberRead();
        }
    }

    public async Task UpdateMemberDetails(MemberUpdateDto member)
    {
        string json = JsonConvert.SerializeObject(member);
        StringContent content = new StringContent(json, Encoding.UTF8, "application/json-patch+json");
        string requestUri = $"api/v1/members/{member.Id}/update-member";

        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            HttpResponseMessage httpResponse = await httpClient.PatchAsync(requestUri, content);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return;
            }
            return;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error patching member details: {MemberId}", member.Id);
            alertService.ShowAlert(e.Message);
            return;
        }
    }

    public async Task<IEnumerable<MemberRead>> GetAllExistingMembersAsync()
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                // fallback to registration token (limited-scope)
                string? regToken = registrationTokenStore.RegistrationToken; // inject IRegistrationTokenStore
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }
            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{MemberUri}/all-members");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<MemberRead>();
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            IEnumerable<MemberRead>? members = JsonConvert.DeserializeObject<IEnumerable<MemberRead>>(stringContent);

            if (members is null || !members.Any())
            {
                logger.LogWarning("No members found.");
                return Enumerable.Empty<MemberRead>();
            }
            return members;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting all members.");
            alertService.ShowAlert(ex.Message);
            return Enumerable.Empty<MemberRead>();
        }
    }

    public async Task UpdateContributionStatusAsync(UpdateUnpaidMemberContributionStatusDto updateUnpaidMemberContributionStatusDto)
    {
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            HttpResponseMessage httpResponse = await httpClient.PatchAsync(
                $"{MemberUri}/update-status",
                new StringContent(JsonConvert.SerializeObject(updateUnpaidMemberContributionStatusDto), Encoding.UTF8, "application/json")
            );

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return;
            }
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error updating member contribution status: {UpdateUnpaidMemberContributionStatusDto}", updateUnpaidMemberContributionStatusDto);
            alertService.ShowAlert(e.Message);
            return;
        }
    }

    public async Task<MemberRead?> CheckExistingMemberByEmailAsync(string email)
    {
        string message = string.Empty;
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            HttpResponseMessage httpResponse = await httpClient.GetAsync($"{MemberUri}/email?email={email}");
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }
            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            MemberRead? member = JsonConvert.DeserializeObject<MemberRead>(stringContent);
            if (member is null)
            {
                message = "No member found";
                logger.LogWarning(message);
                alertService.ShowAlert(message);
                return default;
            }

            return member;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking existing member by email: {Email}", email);
            alertService.ShowAlert(ex.Message);
            return default;
        }
    }

    public async Task<(bool isComplete, MemberRead? member)> IsMemberRegistrationComplete(Guid? memberId)
    {
        if (memberId == null || memberId == Guid.Empty)
            return (false, null);

        MemberRead? member = await GetMemberByIdAsync(memberId);

        if (member == null)
            return (false, null);

        bool isComplete =
            !string.IsNullOrEmpty(member.Title) &&
            !string.IsNullOrEmpty(member.NextOfKin) &&
            !string.IsNullOrEmpty(member.NextOfKinContact) &&
            !string.IsNullOrEmpty(member.Relationship) &&
            member.MembershipDate.HasValue;

        return (isComplete, member);
    }

    public async Task<CampaignMembersResponse> GetCampaignMembersAsync(
        Guid campaignId, 
        int paidPageNumber = 1, 
        int paidPageSize = 20, 
        int unpaidPageNumber = 1, 
        int unpaidPageSize = 20,
        bool bypassCache = false)
    {       
        try
        {
            string? accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            string uri = $"{MemberUri}/campaigns/{campaignId}/paid-unpaid-members?paidPageNumber={paidPageNumber}&paidPageSize={paidPageSize}&unpaidPageNumber={unpaidPageNumber}&unpaidPageSize={unpaidPageSize}&bypassCache={bypassCache}";

            using HttpResponseMessage httpResponse = await httpClient.GetAsync(uri);

            if (!httpResponse.IsSuccessStatusCode)
            {
                throw new HttpRequestException("Unable to load campaign members.", null, httpResponse.StatusCode);
            }

            string stringContent = await httpResponse.Content.ReadAsStringAsync();
            CampaignMembersResponse? response = JsonConvert.DeserializeObject<CampaignMembersResponse>(stringContent);

            if (response == null)
            {
                throw new JsonSerializationException("Campaign members response was null.");
            }

            // Extract pagination metadata from headers
            if (httpResponse.Headers.TryGetValues("X-Paid-Total-Count", out IEnumerable<string>? paidTotalCountValues) &&
                int.TryParse(paidTotalCountValues.First(), out int paidTotalCount))
            {
                response.PaidTotalCount = paidTotalCount;
            }

            if (httpResponse.Headers.TryGetValues("X-Paid-Total-Pages", out IEnumerable<string>? paidTotalPagesValues) &&
                int.TryParse(paidTotalPagesValues.First(), out int paidTotalPages))
            {
                response.PaidTotalPages = paidTotalPages;
            }

            if (httpResponse.Headers.TryGetValues("X-Unpaid-Total-Count", out IEnumerable<string>? unpaidTotalCountValues) &&
                int.TryParse(unpaidTotalCountValues.First(), out int unpaidTotalCount))
            {
                response.UnpaidTotalCount = unpaidTotalCount;
            }

            if (httpResponse.Headers.TryGetValues("X-Unpaid-Total-Pages", out IEnumerable<string>? unpaidTotalPagesValues) &&
                int.TryParse(unpaidTotalPagesValues.First(), out int unpaidTotalPages))
            {
                response.UnpaidTotalPages = unpaidTotalPages;
            }

            response.PaidCurrentPage = ReadPageHeader(httpResponse, "X-Paid-Page-Number", paidPageNumber);
            response.PaidPageSize = ReadPageHeader(httpResponse, "X-Paid-Page-Size", paidPageSize);
            response.UnpaidCurrentPage = ReadPageHeader(httpResponse, "X-Unpaid-Page-Number", unpaidPageNumber);
            response.UnpaidPageSize = ReadPageHeader(httpResponse, "X-Unpaid-Page-Size", unpaidPageSize);

            return response;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Failed to load campaign members. Status: {StatusCode}", ex.StatusCode);
            alertService.ShowAlert(ex.StatusCode == HttpStatusCode.Unauthorized ? "401 Unauthorized." : "Unable to load campaign members. Please retry.");
            throw;
        }
        catch (Newtonsoft.Json.JsonException)
        {
            logger.LogWarning("Invalid campaign members response.");
            alertService.ShowAlert("Unable to load campaign members. Please retry.");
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
