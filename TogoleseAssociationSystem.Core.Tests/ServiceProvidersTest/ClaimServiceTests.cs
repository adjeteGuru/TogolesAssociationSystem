using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Xunit;

namespace TogoleseAssociationSystem.Core.Tests.ServiceProvider
{
    public class ClaimServiceTests
    {
        private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
        private readonly Mock<IAlertService> _alertServiceMock;
        private readonly Mock<ILogger<ClaimService>> _loggerMock;
        private readonly Mock<ITokenStore> _tokenStoreMock;
        private readonly HttpClient _httpClient;
        private readonly ClaimService _claimService;

        public ClaimServiceTests()
        {
            _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
            _alertServiceMock = new Mock<IAlertService>();
            _loggerMock = new Mock<ILogger<ClaimService>>();
            _tokenStoreMock = new Mock<ITokenStore>();
            //_tokenProviderMock
            //    .Setup(x => x.RequestAccessToken())
            //    .ReturnsAsync(new AccessTokenResult(AccessTokenResultStatus.Success, new AccessToken { Value = "dummy-token" }, null, null));
            _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
            {
                BaseAddress = new Uri("http://localhost/")
            };

            _claimService = new ClaimService(_httpClient, _alertServiceMock.Object, _loggerMock.Object, _tokenStoreMock.Object);
        }

        [Fact]
        public async Task CreateClaimAsync_ReturnsClaim_WhenSuccess()
        {
            var claimToAdd = new ClaimToAdd { Name = "Test", MemberId = Guid.NewGuid(), ClaimType = ClaimType.Death };
            var expectedClaim = new ClaimReadDto { Id = Guid.NewGuid(), Name = "Test", MemberId = claimToAdd.MemberId, ClaimType = ClaimType.Death };

            SetupHttpResponse(HttpStatusCode.OK, JsonConvert.SerializeObject(expectedClaim), HttpMethod.Post, "api/v1/claims/create-claim");

            var result = await _claimService.CreateClaimAsync(claimToAdd);

            Assert.NotNull(result);
            Assert.Equal(expectedClaim.Name, result.Name);
            Assert.Equal(expectedClaim.MemberId, result.MemberId);
        }

        [Fact]
        public async Task CreateClaimAsync_ShowsAlert_WhenNoClaimReturned()
        {
            var claimToAdd = new ClaimToAdd { Name = "Test", MemberId = Guid.NewGuid(), ClaimType = ClaimType.Death };

            SetupHttpResponse(HttpStatusCode.OK, "null", HttpMethod.Post, "api/v1/claims/create-claim");

            var result = await _claimService.CreateClaimAsync(claimToAdd);

            Assert.Null(result);
            _alertServiceMock.Verify(a => a.ShowAlert("No claim found"), Times.Once);
        }

        [Fact]
        public async Task CreateClaimAsync_ShowsAlert_OnErrorStatus()
        {
            var claimToAdd = new ClaimToAdd { Name = "Test", MemberId = Guid.NewGuid(), ClaimType = ClaimType.Death };

            SetupHttpResponse(HttpStatusCode.BadRequest, "", HttpMethod.Post, "api/v1/claims/create-claim");

            var result = await _claimService.CreateClaimAsync(claimToAdd);

            Assert.Null(result);
            _alertServiceMock.Verify(a => a.ShowAlert("Bad request."), Times.Once);
        }

        [Fact]
        public async Task CreateClaimAsync_ShowsAlert_OnException()
        {
            var claimToAdd = new ClaimToAdd { Name = "Test", MemberId = Guid.NewGuid(), ClaimType = ClaimType.Death };

            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new Exception("Test exception"));

            var result = await _claimService.CreateClaimAsync(claimToAdd);

            Assert.Null(result);
            _alertServiceMock.Verify(a => a.ShowAlert("Test exception"), Times.Once);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ReturnsClaim_WhenSuccess()
        {
            var id = Guid.NewGuid();
            var expectedClaim = new ClaimReadDto { Id = id, Name = "Test", MemberId = Guid.NewGuid(), ClaimType = ClaimType.Death };

            SetupHttpResponse(HttpStatusCode.OK, JsonConvert.SerializeObject(expectedClaim), HttpMethod.Get, $"api/v1/claims/{id}");

            var result = await _claimService.GetClaimByIdAsync(id);

            Assert.NotNull(result);
            Assert.Equal(expectedClaim.Id, result.Id);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ShowsAlert_WhenNoClaimReturned()
        {
            var id = Guid.NewGuid();

            SetupHttpResponse(HttpStatusCode.OK, "null", HttpMethod.Get, $"api/v1/claims/{id}");

            var result = await _claimService.GetClaimByIdAsync(id);

            Assert.Null(result);
            _alertServiceMock.Verify(a => a.ShowAlert("No claim found"), Times.Once);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ShowsAlert_OnErrorStatus()
        {
            var id = Guid.NewGuid();

            SetupHttpResponse(HttpStatusCode.NotFound, "", HttpMethod.Get, $"api/v1/claims/{id}");

            var result = await _claimService.GetClaimByIdAsync(id);

            Assert.Null(result);
            _alertServiceMock.Verify(a => a.ShowAlert("404 Not Found."), Times.Once);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ShowsAlert_OnException()
        {
            var id = Guid.NewGuid();

            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new Exception("Test exception"));

            var result = await _claimService.GetClaimByIdAsync(id);

            Assert.Null(result);
            _alertServiceMock.Verify(a => a.ShowAlert("Test exception"), Times.Once);
        }

        [Fact]
        public async Task GetClaimsAsync_ReturnsClaims_WhenSuccess()
        {
            var claims = new List<ClaimReadDto>
            {
                new ClaimReadDto { Id = Guid.NewGuid(), Name = "Test1", MemberId = Guid.NewGuid(), ClaimType = ClaimType.Death },
                new ClaimReadDto { Id = Guid.NewGuid(), Name = "Test2", MemberId = Guid.NewGuid(), ClaimType = ClaimType.Death }
            };

            SetupHttpResponse(HttpStatusCode.OK, JsonConvert.SerializeObject(claims), HttpMethod.Get, "api/v1/claims/all");

            var result = await _claimService.GetClaimsAsync();

            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetClaimsAsync_ShowsAlert_WhenNoClaimsReturned()
        {
            SetupHttpResponse(HttpStatusCode.OK, "[]", HttpMethod.Get, "api/v1/claims/all");

            var result = await _claimService.GetClaimsAsync();

            Assert.Empty(result);
            _alertServiceMock.Verify(a => a.ShowAlert("No claims found"), Times.Once);
        }

        [Fact]
        public async Task GetClaimsAsync_ShowsAlert_OnErrorStatus()
        {
            SetupHttpResponse(HttpStatusCode.InternalServerError, "", HttpMethod.Get, "api/v1/claims/all");

            var result = await _claimService.GetClaimsAsync();

            Assert.Empty(result);
            _alertServiceMock.Verify(a => a.ShowAlert("500 Internal Server Error."), Times.Once);
        }

        [Fact]
        public async Task GetClaimsAsync_ShowsAlert_OnException()
        {
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new Exception("Test exception"));

            var result = await _claimService.GetClaimsAsync();

            Assert.Empty(result);
            _alertServiceMock.Verify(a => a.ShowAlert("Test exception"), Times.Once);
        }

        private void SetupHttpResponse(HttpStatusCode statusCode, string content, HttpMethod method, string relativeUri)
        {
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req =>
                        req.Method == method &&
                        req.RequestUri.ToString().EndsWith(relativeUri)),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = statusCode,
                    Content = new StringContent(content)
                });
        }
    }
}
