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

public class ContributionPurposeService(HttpClient httpClient, ILogger<ContributionPurposeService> logger, IAccessTokenProvider tokenProvider, IAlertService alertService) : IContributionPurposeService
{
    private readonly string PurposeUri = "api/v1/contributionpurposes";

    //public Task ClosePurposeAsync(Guid id)
    //{
    //    var purposeToUpdate = new ContributionPurposeToUpdateDto
    //    {
    //        Id = id,
    //        IsOpen = false
    //    };
    //}

    public async Task<ContributionPurposeReadDto> CreateAsync(ContributionPurposeToAddDto dto)
    {
        logger.LogInformation("Request received to create campaign: {CampaignToAdd}", dto);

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
                RequestUri = new Uri($"{PurposeUri}/create-purpose", UriKind.Relative),
                Content = JsonContent.Create(dto)
            });

            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                logger.LogWarning("Failed to create campain. Status Code: {StatusCode}", httpResponse.StatusCode);
                return default;
            }
            var stringContent = await httpResponse.Content.ReadAsStringAsync();
            var purposeReadDto = JsonConvert.DeserializeObject<ContributionPurposeReadDto>(stringContent);
            if (purposeReadDto == null)
            {
                alertService.ShowAlert("No campain found");
                return null;
            }
            logger.LogInformation("Successfully created campain with ID: {Id}", purposeReadDto.Id.ToString());
            return purposeReadDto;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating campain");
            alertService.ShowAlert(ex.Message);
            return default;
        }
    }

    public async Task<IEnumerable<ContributionPurposeReadDto>> GetAllAsync()
    {
        var token = tokenProvider.RequestAccessToken();
        if (token.IsCompletedSuccessfully && token.Result.TryGetToken(out var accessToken))
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
        }
        var httpResponse = await httpClient.GetAsync(PurposeUri);

        if (!httpResponse.IsSuccessStatusCode)
        {
            logger.LogInformation("no contribution purpose found.");
            HandleErrorResponse(httpResponse);
            return Enumerable.Empty<ContributionPurposeReadDto>();
        }
       
        var stringContent = await httpResponse.Content.ReadAsStringAsync();
        var data = JsonConvert.DeserializeObject<IEnumerable<ContributionPurposeReadDto>>(stringContent);
        logger.LogInformation("contribution purposes successfully found");
        return data ?? Enumerable.Empty<ContributionPurposeReadDto>();
    }

    public async Task<ContributionPurposeReadDto> GetByIdAsync(Guid id)
    {
        var token = tokenProvider.RequestAccessToken();
        if (token.IsCompletedSuccessfully && token.Result.TryGetToken(out var accessToken))
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
        }
        var httpResponse = await httpClient.GetAsync($"{PurposeUri}/{id}");

        if (!httpResponse.IsSuccessStatusCode)
        {
            HandleErrorResponse(httpResponse);
            logger.LogWarning("Failed to retrieve campain with ID: {Id}. Status Code: {StatusCode}", id.ToString(), httpResponse.StatusCode);
            return null;
        }

        var stringContent = await httpResponse.Content.ReadAsStringAsync();
        var purposeReadDto = JsonConvert.DeserializeObject<ContributionPurposeReadDto>(stringContent);

        if (purposeReadDto == null)
        {
            alertService.ShowAlert("No campain found");
            return null;
        }
        logger.LogInformation("Successfully found campain with ID: {Id}", purposeReadDto.Id.ToString());
        return purposeReadDto;
    }

    public async Task ClosePurposeAsync(ContributionPurposeToUpdateDto purpose)
    {
        var json = JsonConvert.SerializeObject(purpose);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var newRequestUri = $"{PurposeUri}/" + purpose.Id;
        try
        {
            var token = await tokenProvider.RequestAccessToken();
            if (token.TryGetToken(out var accessToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.Value);
            }
            //var httpResponse = await httpClient.PutAsJsonAsync($"{PurposeUri}/close-purpose/{purpose.Id}", purpose);
            var httpResponse = await httpClient.PutAsync(newRequestUri, content);
            if (!httpResponse.IsSuccessStatusCode)
            {
                HandleErrorResponse(httpResponse);
                logger.LogWarning("Failed to update status for campain with ID: {Id}. Status Code: {StatusCode}", purpose.Id.ToString(), httpResponse.StatusCode);
            }
            else
            {
                logger.LogInformation("Successfully updated status for campain with ID: {Id}", purpose.Id.ToString());
            }
        }
        catch (Exception ex)
        {
            logger.LogError("Error updating status for campain with ID: {Id}", purpose.Id.ToString());
            alertService.ShowAlert(ex.Message);            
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
