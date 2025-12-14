using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Xunit;

namespace TogoleseAssociationSystem.Core.Tests.ServiceProvider
{
    public class CampaignServiceTests
    {
        private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
        private readonly Mock<ILogger<CampaignService>> _loggerMock;
        private readonly Mock<IAccessTokenProvider> _tokenProviderMock;
        private readonly Mock<IAlertService> _alertServiceMock;
        private readonly Mock<ITokenStore> _tokenStoreMock;
        private readonly HttpClient _httpClient;
        private readonly CampaignService _service;

        public CampaignServiceTests()
        {
            _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
            _loggerMock = new Mock<ILogger<CampaignService>>();
          
            _tokenProviderMock = new Mock<IAccessTokenProvider>();
            _tokenProviderMock
                .Setup(x => x.RequestAccessToken())
                .ReturnsAsync(new AccessTokenResult(AccessTokenResultStatus.Success, new AccessToken { Value = "dummy-token" }, null, null));

            _alertServiceMock = new Mock<IAlertService>();
            _tokenStoreMock = new Mock<ITokenStore>();
            _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
            {
                BaseAddress = new Uri("https://localhost/")
            };

            //var tokenResultMock = new Mock<AccessTokenResult>();
            //tokenResultMock.Setup(t => t.TryGetToken(out It.Ref<AccessToken>.IsAny))
            //    .Returns((out AccessToken token) =>
            //    {
            //        token = new AccessToken { Value = "test-token" };
            //        return true;
            //    });

            //_tokenProviderMock.Setup(t => t.RequestAccessToken(It.IsAny<AccessTokenRequestOptions>()))
            //    .ReturnsAsync(tokenResultMock.Object);

            _service = new CampaignService(_httpClient, _loggerMock.Object, _tokenStoreMock.Object, _alertServiceMock.Object);
        }

        [Fact]
        public async Task CreateAsync_ReturnsCampaignReadDto_OnSuccess()
        {
            var dto = new CampaignToAddDto { CampaignName = "Test", StartDate = DateTime.UtcNow, Description = "desc", ClaimType = ClaimType.Death, Status = Status.Opened, FullName = "John Doe" };
            var expected = new CampaignReadDto { Id = Guid.NewGuid(), CampaignName = "Test" };
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonConvert.SerializeObject(expected))
            };

            SetupHttpSendAsync(response);

            var result = await _service.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(expected.CampaignName, result.CampaignName);
        }

        [Fact]
        public async Task CreateAsync_ReturnsNull_OnFailure()
        {
            var dto = new CampaignToAddDto { CampaignName = "Test" };
            var response = new HttpResponseMessage(HttpStatusCode.BadRequest);

            SetupHttpSendAsync(response);

            var result = await _service.CreateAsync(dto);

            Assert.Null(result);
            _alertServiceMock.Verify(a => a.ShowAlert(It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task GetAllOpenedCampaignsAsync_ReturnsCampaigns_OnSuccess()
        {
            var expected = new List<CampaignReadDto> { new CampaignReadDto { Id = Guid.NewGuid(), CampaignName = "Test" } };
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonConvert.SerializeObject(expected))
            };

            SetupHttpGetAsync($"{_service.GetType().GetField("CampaignUri", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_service)}/opened-campaigns", response);

            var result = await _service.GetAllOpenedCampaignsAsync();

            Assert.NotNull(result);
            Assert.Single(result);
        }

        [Fact]
        public async Task GetAllOpenedCampaignsAsync_ReturnsEmpty_OnFailure()
        {
            var response = new HttpResponseMessage(HttpStatusCode.NotFound);

            SetupHttpGetAsync($"{_service.GetType().GetField("CampaignUri", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_service)}/opened-campaigns", response);

            var result = await _service.GetAllOpenedCampaignsAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetCampaignByIdAsync_ReturnsCampaign_OnSuccess()
        {
            var id = Guid.NewGuid();
            var expected = new CampaignReadDto { Id = id, CampaignName = "Test" };
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonConvert.SerializeObject(expected))
            };

            SetupHttpGetAsync($"api/v1/campaigns/{id}", response);

            var result = await _service.GetCampaignByIdAsync(id);

            Assert.NotNull(result);
            Assert.Equal(id, result.Id);
        }

        [Fact]
        public async Task GetCampaignByIdAsync_ReturnsNull_OnNotFound()
        {
            var id = Guid.NewGuid();
            var response = new HttpResponseMessage(HttpStatusCode.NotFound);

            SetupHttpGetAsync($"api/v1/campaigns/{id}", response);

            var result = await _service.GetCampaignByIdAsync(id);

            Assert.Null(result);
        }

        [Fact]
        public async Task CloseCampaignAsync_LogsWarning_OnFailure()
        {
            var dto = new CampaignToUpdateDto { Id = Guid.NewGuid() };
            var response = new HttpResponseMessage(HttpStatusCode.BadRequest);

            SetupHttpPutAsync($"api/v1/campaigns/{dto.Id}", response);

            await _service.CloseCampaignAsync(dto);

            _alertServiceMock.Verify(a => a.ShowAlert(It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Fact]
        public async Task FetchUnpaidContributionLogsAsync_ReturnsLogs_OnSuccess()
        {
            var expected = new List<UnpaidContributionLogDto> { new UnpaidContributionLogDto { Id = Guid.NewGuid(), MemberId = Guid.NewGuid(), CampaignId = Guid.NewGuid(), LoggedAt = DateTime.UtcNow } };
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonConvert.SerializeObject(expected))
            };

            SetupHttpGetAsync("api/v1/campaigns/unpaid-contributions", response);

            var result = await _service.FetchUnpaidContributionLogsAsync();

            Assert.NotNull(result);
            Assert.Single(result);
        }

        [Fact]
        public async Task FetchUnpaidContributionLogsAsync_ReturnsEmpty_OnFailure()
        {
            var response = new HttpResponseMessage(HttpStatusCode.InternalServerError);

            SetupHttpGetAsync("api/v1/campaigns/unpaid-contributions", response);

            var result = await _service.FetchUnpaidContributionLogsAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllClosedCampaignsAsync_ReturnsCampaigns_OnSuccess()
        {
            var expected = new List<CampaignReadDto> { new CampaignReadDto { Id = Guid.NewGuid(), CampaignName = "Closed" } };
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonConvert.SerializeObject(expected))
            };

            SetupHttpGetAsync("api/v1/campaigns/closed-campaigns", response);

            var result = await _service.GetAllClosedCampaignsAsync();

            Assert.NotNull(result);
            Assert.Single(result);
        }

        [Fact]
        public async Task RemoveUnpaidContributionLogAsync_AlertsOnSuccess()
        {
            var dto = new UnpaidToRemoveDto { MemberId = Guid.NewGuid(), CampaignId = Guid.NewGuid() };
            var response = new HttpResponseMessage(HttpStatusCode.OK);

            SetupHttpPostAsync("api/v1/campaigns/remove-unpaid-log", response);

            await _service.RemoveUnpaidContributionLogAsync(dto);

            _alertServiceMock.Verify(a => a.ShowAlert(It.Is<string>(s => s.Contains("Successfully"))), Times.Once);
        }

        [Fact]
        public async Task RemoveUnpaidContributionLogAsync_AlertsOnFailure()
        {
            var dto = new UnpaidToRemoveDto { MemberId = Guid.NewGuid(), CampaignId = Guid.NewGuid() };
            var response = new HttpResponseMessage(HttpStatusCode.BadRequest);

            SetupHttpPostAsync("api/v1/campaigns/remove-unpaid-log", response);
            await _service.RemoveUnpaidContributionLogAsync(dto);
          
            _alertServiceMock.Verify(a => a.ShowAlert(It.IsAny<string>()), Times.AtLeastOnce);
        }

        private void SetupHttpSendAsync(HttpResponseMessage response)
        {
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);
        }

        private void SetupHttpGetAsync(string expectedUri, HttpResponseMessage response)
        {
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Get && req.RequestUri != null && req.RequestUri.ToString().Contains(expectedUri)),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);
        }

        private void SetupHttpPutAsync(string expectedUri, HttpResponseMessage response)
        {
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Put && req.RequestUri != null && req.RequestUri.ToString().Contains(expectedUri)),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);
        }

        private void SetupHttpPostAsync(string expectedUri, HttpResponseMessage response)
        {
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => req.Method == HttpMethod.Post && req.RequestUri != null && req.RequestUri.ToString().Contains(expectedUri)),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);
        }
    }
}
