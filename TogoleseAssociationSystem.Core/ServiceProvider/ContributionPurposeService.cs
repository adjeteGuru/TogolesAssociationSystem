using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Core.ServiceProvider;

public class ContributionPurposeService(HttpClient httpClient, ILogger<ContributionPurposeService> logger, IAccessTokenProvider tokenProvider, IAlertService alertService) : IContributionPurposeService
{
    private readonly string PurposeUri = "api/v1/contributionpurposes";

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

    //public Task<IEnumerable<ContributionPurposeDto>> GetAllAsync()
    //{
    //    return Task.FromResult(_purposes.Select(p => new ContributionPurposeDto
    //    {
    //        Id = p.Id,
    //        PurposeName = p.Name,
    //        StartDate = p.StartDate,
    //        EndDate = p.EndDate,
    //        IsOpen = p.IsOpen
    //    }));
    //}

    //public Task<ContributionPurposeDto?> GetByIdAsync(Guid id)
    //{
    //    return Task.FromResult(_purposes
    //            .Where(p => p.Id == id)
    //            .Select(p => new ContributionPurposeDto
    //            {
    //                Id = p.Id,
    //                PurposeName = p.Name,
    //                StartDate = p.StartDate,
    //                EndDate = p.EndDate,
    //                IsOpen = p.IsOpen
    //            })
    //            .FirstOrDefault());
    //}

    //public Task<ContributionPurposeDto> CreateAsync(ContributionPurposeDto dto)
    //{
    //    var entity = new ContributionPurpose
    //    {
    //        Id = Guid.NewGuid(),
    //        StartDate = DateTime.UtcNow,
    //        IsOpen = true
    //    };
    //    _purposes.Add(entity);
    //    return Task.FromResult(new ContributionPurposeDto
    //    {
    //        Id = entity.Id,
    //        PurposeName = entity.Name,
    //        StartDate = entity.StartDate,
    //        IsOpen = entity.IsOpen
    //    });
    //}

    //public Task CloseAsync(Guid id)
    //{
    //    var entity = _purposes.FirstOrDefault(p => p.Id == id);
    //    if (entity != null)
    //    {
    //        entity.IsOpen = false;
    //        entity.EndDate = DateTime.UtcNow;
    //    }
    //    return Task.CompletedTask;
    //}

    //public Task OpenAsync(Guid id)
    //{
    //    var entity = _purposes.FirstOrDefault(p => p.Id == id);
    //    if (entity != null)
    //    {
    //        entity.IsOpen = true;
    //        entity.StartDate = DateTime.UtcNow;
    //        entity.EndDate = null;
    //    }
    //    return Task.CompletedTask;
    //}
}
