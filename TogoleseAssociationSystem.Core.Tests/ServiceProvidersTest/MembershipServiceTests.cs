using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Xunit;

namespace TogoleseAssociationSystem.Core.Tests.ServiceProvider
{
    public class MembershipServiceTests
    {
        private readonly Mock<IAlertService> _alertServiceMock;
        private readonly Mock<ILogger<MembershipService>> _loggerMock;
        private readonly Mock<ITokenStore> _tokenStoreMock;

        //private readonly Mock<IAccessTokenProvider> _tokenProviderMock;
        private readonly Mock<AccessTokenResult> _accessTokenResultMock;
        private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
        private readonly HttpClient _httpClient;
        private readonly MembershipService _service;

        public MembershipServiceTests()
        {
            _alertServiceMock = new Mock<IAlertService>();
            _loggerMock = new Mock<ILogger<MembershipService>>();
            _tokenStoreMock = new Mock<ITokenStore>();
            //_tokenProviderMock = new Mock<IAccessTokenProvider>();
            //_tokenProviderMock
            //    .Setup(x => x.RequestAccessToken())
            //    .ReturnsAsync(new AccessTokenResult(AccessTokenResultStatus.Success, new AccessToken { Value = "dummy-token" }, null, null));
            _accessTokenResultMock = new Mock<AccessTokenResult>();
            _httpMessageHandlerMock = new Mock<HttpMessageHandler>(MockBehavior.Strict);

            _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
            {
                BaseAddress = new Uri("https://localhost/")
            };

            _service = new MembershipService(_httpClient, _alertServiceMock.Object, _loggerMock.Object, _tokenStoreMock.Object);
        }

        [Fact]
        public async Task ConfirmMembershipPaymentAsync_SuccessfulRequest_LogsAndNoAlert()
        {
            // Arrange
            //SetupTokenProvider();
            var contribution = new ContributionToUpdate { Id = Guid.NewGuid(), ContributionName = "Test" };
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req =>
                        req.Method == HttpMethod.Post &&
                        req.RequestUri.ToString().EndsWith("api/v1/memberships/create-webhook")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK))
                .Verifiable();

            // Act
            await _service.ConfirmMembershipPaymentAsync(contribution);

            // Assert
            _alertServiceMock.Verify(a => a.ShowAlert(It.IsAny<string>()), Times.Never);
            _loggerMock.Verify(l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Successfully confirmed membership payment")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest, "Bad request.")]
        [InlineData(HttpStatusCode.Unauthorized, "401 Unauthorized.")]
        [InlineData(HttpStatusCode.Forbidden, "403 Forbidden.")]
        [InlineData(HttpStatusCode.NotFound, "404 Not Found.")]
        [InlineData(HttpStatusCode.InternalServerError, "500 Internal Server Error.")]
        public async Task ConfirmMembershipPaymentAsync_ErrorStatus_ShowsCorrectAlert(HttpStatusCode statusCode, string expectedAlert)
        {
            // Arrange
            //SetupTokenProvider();
            var contribution = new ContributionToUpdate { Id = Guid.NewGuid(), ContributionName = "Test" };
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(statusCode))
                .Verifiable();

            // Act
            await _service.ConfirmMembershipPaymentAsync(contribution);

            // Assert
            _alertServiceMock.Verify(a => a.ShowAlert(expectedAlert), Times.Once);
        }

        [Fact]
        public async Task ConfirmMembershipPaymentAsync_Exception_ShowsGenericAlert()
        {
            // Arrange
           // SetupTokenProvider();
            var contribution = new ContributionToUpdate { Id = Guid.NewGuid(), ContributionName = "Test" };
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new Exception("Network error"));

            // Act
            await _service.ConfirmMembershipPaymentAsync(contribution);

            // Assert
            _alertServiceMock.Verify(a => a.ShowAlert("An error occurred while confirming the payment."), Times.Once);
        }

        [Fact]
        public async Task CreateMembershipAsync_SuccessfulRequest_ReturnsMembership()
        {
            // Arrange
           // SetupTokenProvider();
            var contributionToAdd = new ContributionToAdd
            {
                CampaignId = Guid.NewGuid(),
                CampaignName = "Test",
                Amount = 100,
                Currency = "USD",
                DateOfContribution = DateTime.UtcNow,
                MemberId = Guid.NewGuid(),
                MemberFirstName = "John",
                MemberLastName = "Doe",
                PaymentStatus = PaymentStatus.Paid
            };
            var expectedDto = new ContributionReadDto
            {
                Id = Guid.NewGuid(),
                CampaignId = contributionToAdd.CampaignId,
                CampaignName = contributionToAdd.CampaignName,
                Amount = 100,
                Currency = "USD",
                DateOfContribution = contributionToAdd.DateOfContribution,
                MemberId = contributionToAdd.MemberId,
                MemberName = "John Doe",
                PaymentUrl = "http://pay",
                PaymentStatus = PaymentStatus.Paid
            };
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonConvert.SerializeObject(expectedDto))
            };
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req =>
                        req.Method == HttpMethod.Post &&
                        req.RequestUri.ToString().EndsWith("api/v1/memberships/create-membership")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);

            // Act
            var result = await _service.CreateMembershipAsync(contributionToAdd);

            // Assert
            Assert.Equal(expectedDto.CampaignId, result.CampaignId);
            Assert.Equal(expectedDto.MemberId, result.MemberId);
            Assert.Equal(expectedDto.PaymentStatus, result.PaymentStatus);
            _alertServiceMock.Verify(a => a.ShowAlert(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task CreateMembershipAsync_ErrorStatus_ReturnsEmptyDtoAndShowsAlert()
        {
            // Arrange
           // SetupTokenProvider();
            var contributionToAdd = new ContributionToAdd
            {
                CampaignId = Guid.NewGuid(),
                CampaignName = "Test",
                Amount = 100,
                Currency = "USD",
                DateOfContribution = DateTime.UtcNow,
                MemberId = Guid.NewGuid(),
                MemberFirstName = "John",
                MemberLastName = "Doe",
                PaymentStatus = PaymentStatus.Paid
            };
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.BadRequest));

            // Act
            var result = await _service.CreateMembershipAsync(contributionToAdd);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(Guid.Empty, result.Id);
            _alertServiceMock.Verify(a => a.ShowAlert("Bad request."), Times.Once);
        }

        [Fact]
        public async Task CreateMembershipAsync_NullMembership_ShowsNoMemberFoundAlert()
        {
            // Arrange
           // SetupTokenProvider();
            var contributionToAdd = new ContributionToAdd
            {
                CampaignId = Guid.NewGuid(),
                CampaignName = "Test",
                Amount = 100,
                Currency = "USD",
                DateOfContribution = DateTime.UtcNow,
                MemberId = Guid.NewGuid(),
                MemberFirstName = "John",
                MemberLastName = "Doe",
                PaymentStatus = PaymentStatus.Paid
            };
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("null")
            };
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);

            // Act
            var result = await _service.CreateMembershipAsync(contributionToAdd);

            // Assert
            _alertServiceMock.Verify(a => a.ShowAlert("No member found"), Times.Once);
        }

        [Fact]
        public async Task CreateMembershipAsync_Exception_ReturnsEmptyDtoAndShowsAlert()
        {
            // Arrange
           // SetupTokenProvider();
            var contributionToAdd = new ContributionToAdd
            {
                CampaignId = Guid.NewGuid(),
                CampaignName = "Test",
                Amount = 100,
                Currency = "USD",
                DateOfContribution = DateTime.UtcNow,
                MemberId = Guid.NewGuid(),
                MemberFirstName = "John",
                MemberLastName = "Doe",
                PaymentStatus = PaymentStatus.Paid
            };
            _httpMessageHandlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new Exception("Test error"));

            // Act
            var result = await _service.CreateMembershipAsync(contributionToAdd);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(Guid.Empty, result.Id);
            _alertServiceMock.Verify(a => a.ShowAlert("Test error"), Times.Once);
        }
    }
}
