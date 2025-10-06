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
    private const string MemberUri = "api/v1/members";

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
            var httpResponse = await httpClient.GetAsync($"{MemberUri}/{id}");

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

            var httpResponse = await httpClient.GetAsync($"{MemberUri}?filter={filter}&currentPage={currentPage}&itemsPerPage={itemsPerPage}");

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

            var httpResponse = await httpClient.PostAsJsonAsync($"{MemberUri}/create-member", memberToAdd);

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

    public async Task<MemberRead> UpdateMemberDetails(MemberUpdateDto member)
    {
        logger.LogInformation("Request received to update member details: {Member}", member);
        var json = JsonConvert.SerializeObject(member);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var newRequestUri = $"{MemberUri}/" + member.Id;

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
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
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

    //public Task UpdateUnpaidMemberDetails(MemberRead unpaidMember)
    //{
    //    throw new NotImplementedException();
    //}

    public Task UpdateContributionStatusAsync(UpdateUnpaidMemberContributionStatusDto updateUnpaidMemberContributionStatusDto)
    {
        throw new NotImplementedException();
    }
}
