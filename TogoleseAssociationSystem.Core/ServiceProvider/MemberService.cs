using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Core.ServiceProvider;

public class MemberService(HttpClient httpClient, IAlertService alertService, ILogger<MemberService> logger, IAccessTokenProvider tokenProvider) : IMemberService
{
    private static readonly string RequestUri = "api/members";
    private static readonly string MembershipUri = "api/memberships";
    private static readonly string ClaimUri = "api/claims";

    public async Task<Guid?> CheckExistingMemberByNameAsync(string firstname, string lastname, string? email = null)
    {
        logger.LogInformation("Request received to check existing member");
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            string uri = $"{RequestUri}/name?firstname={firstname}&lastname={lastname}";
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

    public async Task<MemberRead?> GetMemberByIdAsync(Guid id)
    {
        logger.LogInformation("Request received to get member by ID: {Id}", id);
       
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.GetAsync($"{RequestUri}/{id}");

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
            logger.LogInformation("Successfully retrieved member by ID: {Id}", memberRead.Id.ToString());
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
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var httpResponse = await httpClient.GetAsync($"{RequestUri}?filter={filter}&currentPage={currentPage}&itemsPerPage={itemsPerPage}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return [];
            }

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var paginatedMembers = JsonConvert.DeserializeObject<IEnumerable<MemberRead>>(stringContent);

            if (paginatedMembers is null || !paginatedMembers.Any())
            {
                logger.LogWarning("No members found for the given filter and pagination.");
                return [];
            }

            logger.LogInformation("Successfully retrieved members.");
            return paginatedMembers;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting members with filter: {Filter}, currentPage: {CurrentPage}, itemsPerPage: {ItemsPerPage}", filter, currentPage, itemsPerPage);
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task<MemberRead> CreateMemberAsync(MemberToAdd memberToAdd)
    {
        logger.LogInformation("Request received to create member: {MemberToAdd}", memberToAdd);
       
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var httpResponse = await httpClient.PostAsJsonAsync($"{RequestUri}", memberToAdd);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var member = JsonConvert.DeserializeObject<MemberRead>(stringContent);

            if (member is null)
            {
                alertService.ShowAlert("No member found");
            }
            logger.LogInformation("Successfully created member with ID: {Id}", member.Id.ToString());
            return member;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error creating member: {MemberToAdd}", memberToAdd);
            alertService.ShowAlert(e.Message);
            return default;
        }
    }

    public async Task<MembershipContributionReadDto> CreateMembershipAsync(MembershipContributionToAdd contributionToAdd)
    {
        logger.LogInformation("Request received to create membership contribution: {ContributionToAdd}", contributionToAdd);
      
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.PostAsJsonAsync($"{MembershipUri}", contributionToAdd);
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var membership = JsonConvert.DeserializeObject<MembershipContributionReadDto>(stringContent);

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
            return default;
        }
    }

    public async Task<MemberRead> UpdateMemberDetails(MemberUpdateDto member)
    {
        logger.LogInformation("Request received to update member details: {Member}", member);
        var json = JsonConvert.SerializeObject(member);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var newRequestUri = $"api/member/" + member.Id;

        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.PutAsync(newRequestUri, content);
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return default;
            }
            var responseContent = await httpResponse.Content.ReadAsStringAsync();
            var memberUpdated = JsonConvert.DeserializeObject<MemberRead>(responseContent);

            if (memberUpdated == null)
            {
                alertService.ShowAlert("No member found");
            }
            logger.LogInformation("Successfully updated member with ID: {Id}", memberUpdated.Id.ToString());
            return memberUpdated;

            //var errorContent = await httpResponse.Content.ReadAsStringAsync();
            //var failureResponse = JsonConvert.DeserializeObject<FailureResponseModel>(errorContent)?.Detail;

            //if (failureResponse != null)
            //{
            //    alertService.ShowAlert(failureResponse);
            //}
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error updating member details: {Member}", member);
            alertService.ShowAlert(e.Message);
            return default;
        }
    }

    public async Task<IEnumerable<MemberRead>> GetAllExistingMembersAsync()
    {
        logger.LogInformation("Request received to get all existing members");
     
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.GetAsync($"{RequestUri}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return [];
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var membersRead = JsonConvert.DeserializeObject<IEnumerable<MemberRead>>(stringContent);
            if (membersRead == null)
            {
                return [];
            }
            logger.LogInformation("Successfully retrieved all existing members.");
            return membersRead;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting all existing members");
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task<IEnumerable<MembershipContributionReadDto>> GetAllMembershipsAsync()
    {
        logger.LogInformation("Request received to get all memberships");
      
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.GetAsync($"{MembershipUri}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return [];
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var membershipsRead = JsonConvert.DeserializeObject<IEnumerable<MembershipContributionReadDto>>(stringContent);
            if (membershipsRead is null || !membershipsRead.Any())
            {
                alertService.ShowAlert("No member found");
                return [];
            }
            logger.LogInformation("Successfully retrieved memberships.");
            return membershipsRead;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting all memberships");
            alertService.ShowAlert(ex.Message);
            return [];
        }
    }

    public async Task<ClaimReadDto> CreateClaimAsync(ClaimToAdd claimToAdd)
    {
        logger.LogInformation("Request received to create claim: {ClaimToAdd}", claimToAdd);

        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.SendAsync(new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                RequestUri = new Uri(httpClient.BaseAddress + ClaimUri),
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
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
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

    public async Task UpdateClaimAsync(ClaimToUpdate claimToAdd)
    {
        logger.LogInformation("Request received to update claim: {ClaimToAdd}", claimToAdd);
        var json = JsonConvert.SerializeObject(claimToAdd);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var newRequestUri = $"{ClaimUri}/{claimToAdd.Id}";

        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.PutAsync(newRequestUri, content);

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return;
            }
            var responseContent = await httpResponse.Content.ReadAsStringAsync();
            var updatedClaim = JsonConvert.DeserializeObject<ClaimReadDto>(responseContent);

            if (updatedClaim is null)
            {
                alertService.ShowAlert("No claim found");
            }

            logger.LogInformation("Successfully updated member's claim with ID: {Id}", updatedClaim.MemberId.ToString());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating claim: {ClaimToAdd}", claimToAdd);
            alertService.ShowAlert(ex.Message);
        }
    }

    public async Task<IEnumerable<ClaimReadDto>> GetClaimsByMemberIdAsync(Guid id)
    {
        logger.LogInformation("Request received to get claims by member ID: {Id}", id);
      
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            var httpResponse = await httpClient.GetAsync($"{ClaimUri}/member/{id}");

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                return [];
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var claimsRead = JsonConvert.DeserializeObject<IEnumerable<ClaimReadDto>>(stringContent);
            if (claimsRead == null || !claimsRead.Any())
            {
                alertService.ShowAlert("No claim found");
                return [];
            }
            logger.LogInformation("Successfully retrieved member's claims with ID: {Id}", id.ToString());
            return claimsRead;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting claims by member ID: {Id}", id);
            alertService.ShowAlert(ex.Message);
        }

        return [];
    }

    public async Task ConfirmMembershipPaymentAsync(MembershipContributionToUpdate contributionToUpdate)
    {
        logger.LogInformation("Request received to confirm membership payment for contribution ID: {ContributionId}", contributionToUpdate.Id);
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }

            var httpResponse = await httpClient.PostAsJsonAsync($"{MembershipUri}/create-webhook", contributionToUpdate);
            
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
            }

            logger.LogInformation("Successfully confirmed membership payment for contribution ID: {ContributionId}", contributionToUpdate.Id);

            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            //var membershipDto = JsonConvert.DeserializeObject<MembershipContributionReadDto>(stringContent);
           
            //return membershipDto ?? new MembershipContributionReadDto();
        }
        catch (Exception)
        {
            logger.LogError("Error confirming membership payment for contribution ID: {ContributionId}", contributionToUpdate.Id);

            alertService.ShowAlert("An error occurred while confirming the payment.");
        }

        //return new MembershipContributionReadDto();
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
