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
        logger.LogInformation("Request received to check existing member");
        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                // fallback to registration token (limited-scope)
                var regToken = registrationTokenStore.RegistrationToken;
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

            var httpResponse = await httpClient.GetAsync(uri);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var memberId = JsonConvert.DeserializeObject<Guid?>(stringContent);

            if (memberId is not null)
            {
                logger.LogInformation("Member exists: {Name}", $"{firstname} {lastname}");
                return memberId;
            }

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
        logger.LogInformation("Request received to get member by ID: {Id}, page: {Page}, pageSize: {PageSize}", id, pageNumber, pageSize);

        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                // fallback to registration token (limited-scope)
                var regToken = registrationTokenStore.RegistrationToken;
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }

            // Use new query parameters for optimized API call with pagination
            var httpResponse = await httpClient.GetAsync($"{MemberUri}/{id}?excludeZeroAmounts=true&includeTotals=true&pageNumber={pageNumber}&pageSize={pageSize}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var memberRead = JsonConvert.DeserializeObject<MemberRead>(stringContent);
            if (memberRead == null)
            {
                alertService.ShowAlert("No member found");
                return default;
            }

            // Extract pagination info from headers
            if (httpResponse.Headers.TryGetValues("X-Total-Count", out var totalCountValues) &&
                int.TryParse(totalCountValues.First(), out var totalCount))
            {
                memberRead.TotalContributionsCount = totalCount;
            }

            if (httpResponse.Headers.TryGetValues("X-Total-Pages", out var totalPagesValues) &&
                int.TryParse(totalPagesValues.First(), out var totalPages))
            {
                memberRead.TotalPages = totalPages;
            }

            memberRead.CurrentPage = pageNumber;
            memberRead.PageSize = pageSize;

            logger.LogInformation("Successfully retrieved member by ID: {Id} with {DisplayedCount} memberships (page {Page} of {TotalPages}, total: {TotalCount})", 
                memberRead.Id, memberRead.Memberships?.Count ?? 0, pageNumber, memberRead.TotalPages, memberRead.TotalContributionsCount);
            return memberRead;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting member by ID: {Id}", id);
            alertService.ShowAlert(ex.Message);
            return default;
        }
    }

    public async Task<IEnumerable<MemberRead>> GetMembersAsync(int currentPage, int itemsPerPage, string? filter = null)
    {
        try
        {
            logger.LogInformation("Request received to get members with filter: {Filter}, currentPage: {CurrentPage}, itemsPerPage: {ItemsPerPage}", filter, currentPage, itemsPerPage);
            var accessToken = tokenStore.AccessToken;

            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                var regToken = registrationTokenStore.RegistrationToken;
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }

            var queryParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(filter))
            {
                queryParts.Add($"filter={Uri.EscapeDataString(filter)}");
            }
            queryParts.Add($"currentPage={currentPage}");
            queryParts.Add($"itemsPerPage={itemsPerPage}");
            var uri = $"{MemberUri}?{string.Join('&', queryParts)}";

            var httpResponse = await httpClient.GetAsync(uri);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                LastTotalCount = 0;
                return Enumerable.Empty<MemberRead>();
            }

            // Read total count header if present
            LastTotalCount = 0;
            if (httpResponse.Headers.TryGetValues("X-Total-Count", out var headerValues))
            {
                var header = headerValues.FirstOrDefault();
                if (!string.IsNullOrEmpty(header) && int.TryParse(header, out var parsed))
                {
                    LastTotalCount = parsed;
                }
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var paginatedMembers = JsonConvert.DeserializeObject<IEnumerable<MemberRead>>(stringContent);

            if (paginatedMembers is null || !paginatedMembers.Any())
            {
                logger.LogWarning("No members found for the given filter and pagination.");
                return Enumerable.Empty<MemberRead>();
            }

            logger.LogInformation("Successfully retrieved members. Count: {Count}", paginatedMembers.Count());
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
        logger.LogInformation("Request received to create member: {MemberToAdd}", memberToAdd);

        try
        {
            var accessToken = tokenStore.AccessToken;

            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                var regToken = registrationTokenStore.RegistrationToken;
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }

            var httpResponse = await httpClient.PostAsJsonAsync($"{MemberUri}/create-member", memberToAdd);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return new MemberRead();
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var member = JsonConvert.DeserializeObject<MemberRead>(stringContent);
            if (member is null)
            {
                var message = "No member found in the response.";
                logger.LogWarning(message);
                alertService.ShowAlert(message);
                return new MemberRead();
            }

            logger.LogInformation("Successfully created member with ID: {MemberId}", member.Id);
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
        logger.LogInformation("Request received to patch member details: {MemberId}", member.Id);

        var json = JsonConvert.SerializeObject(member);
        var content = new StringContent(json, Encoding.UTF8, "application/json-patch+json");
        var requestUri = $"api/v1/members/{member.Id}/update-member";

        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            var httpResponse = await httpClient.PatchAsync(requestUri, content);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return;
            }

            logger.LogInformation("Successfully patched member with ID: {Id}", member.Id.ToString());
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
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            else
            {
                // fallback to registration token (limited-scope)
                var regToken = registrationTokenStore.RegistrationToken; // inject IRegistrationTokenStore
                if (!string.IsNullOrEmpty(regToken))
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", regToken);
                }
            }
            var httpResponse = await httpClient.GetAsync($"{MemberUri}/all-members");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return Enumerable.Empty<MemberRead>();
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var members = JsonConvert.DeserializeObject<IEnumerable<MemberRead>>(stringContent);

            if (members is null || !members.Any())
            {
                logger.LogWarning("No members found.");
                return Enumerable.Empty<MemberRead>();
            }

            logger.LogInformation("Successfully retrieved all members.");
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
        logger.LogInformation("Request received to update member contribution status");
        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.PatchAsync(
                $"{MemberUri}/update-status",
                new StringContent(JsonConvert.SerializeObject(updateUnpaidMemberContributionStatusDto), Encoding.UTF8, "application/json")
            );

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return;
            }

            logger.LogInformation("Successfully updated member contribution status");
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
        var message = string.Empty;
        logger.LogInformation("Request received to check existing member by email: {Email}", email);
        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
            var httpResponse = await httpClient.GetAsync($"{MemberUri}/email?email={email}");
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var member = JsonConvert.DeserializeObject<MemberRead>(stringContent);
            if (member is null)
            {
                message = "No member found";
                logger.LogWarning(message);
                alertService.ShowAlert(message);
                return default;
            }
            message = $"Member exists with email: {email}";
            logger.LogInformation(message);
            return member;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking existing member by email: {Email}", email);
            alertService.ShowAlert(ex.Message);
            return default;
        }
    }

    public async Task<(bool isComplete, MemberRead member)> IsMemberRegistrationComplete(Guid? memberId)
    {
        var member = await GetMemberByIdAsync(memberId);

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
        int unpaidPageSize = 20)
    {
        logger.LogInformation("Request received to get paid/unpaid members for campaign: {CampaignId}, paidPage: {PaidPage}/{PaidSize}, unpaidPage: {UnpaidPage}/{UnpaidSize}", 
            campaignId, paidPageNumber, paidPageSize, unpaidPageNumber, unpaidPageSize);
        try
        {
            var accessToken = tokenStore.AccessToken;
            if (!string.IsNullOrEmpty(accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }

            var httpResponse = await httpClient.GetAsync(
                $"{MemberUri}/campaigns/{campaignId}/paid-unpaid-members?paidPageNumber={paidPageNumber}&paidPageSize={paidPageSize}&unpaidPageNumber={unpaidPageNumber}&unpaidPageSize={unpaidPageSize}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return new CampaignMembersResponse
                {
                    PaidMembers = [],
                    UnpaidMembers = [],
                    TotalAmount = 0m
                };
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var response = JsonConvert.DeserializeObject<CampaignMembersResponse>(stringContent);

            if (response == null)
            {
                logger.LogWarning("No campaign members response received for campaign: {CampaignId}", campaignId);
                return new CampaignMembersResponse
                {
                    PaidMembers = [],
                    UnpaidMembers = [],
                    TotalAmount = 0m
                };
            }

            // Extract pagination metadata from headers
            if (httpResponse.Headers.TryGetValues("X-Paid-Total-Count", out var paidTotalCountValues) &&
                int.TryParse(paidTotalCountValues.First(), out var paidTotalCount))
            {
                response.PaidTotalCount = paidTotalCount;
            }

            if (httpResponse.Headers.TryGetValues("X-Paid-Total-Pages", out var paidTotalPagesValues) &&
                int.TryParse(paidTotalPagesValues.First(), out var paidTotalPages))
            {
                response.PaidTotalPages = paidTotalPages;
            }

            if (httpResponse.Headers.TryGetValues("X-Unpaid-Total-Count", out var unpaidTotalCountValues) &&
                int.TryParse(unpaidTotalCountValues.First(), out var unpaidTotalCount))
            {
                response.UnpaidTotalCount = unpaidTotalCount;
            }

            if (httpResponse.Headers.TryGetValues("X-Unpaid-Total-Pages", out var unpaidTotalPagesValues) &&
                int.TryParse(unpaidTotalPagesValues.First(), out var unpaidTotalPages))
            {
                response.UnpaidTotalPages = unpaidTotalPages;
            }

            response.PaidCurrentPage = paidPageNumber;
            response.PaidPageSize = paidPageSize;
            response.UnpaidCurrentPage = unpaidPageNumber;
            response.UnpaidPageSize = unpaidPageSize;

            logger.LogInformation("Successfully retrieved campaign members for campaign: {CampaignId}. Paid: {PaidCount}/{PaidTotal} (page {PaidPage}), Unpaid: {UnpaidCount}/{UnpaidTotal} (page {UnpaidPage}), Total: {Total}",
                campaignId, response.PaidMembers?.Count() ?? 0, response.PaidTotalCount, paidPageNumber,
                response.UnpaidMembers?.Count() ?? 0, response.UnpaidTotalCount, unpaidPageNumber, response.TotalAmount);
            return response;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting campaign members for campaign: {CampaignId}", campaignId);
            alertService.ShowAlert(ex.Message);
            return new CampaignMembersResponse
            {
                PaidMembers = [],
                UnpaidMembers = [],
                TotalAmount = 0m
            };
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
