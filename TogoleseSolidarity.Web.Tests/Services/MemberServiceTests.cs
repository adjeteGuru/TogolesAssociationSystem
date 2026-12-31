using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Services;

public class MemberServiceCleanupTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Mock<IAlertService> _alertServiceMock;
    private readonly Mock<ILogger<MembershipService>> _loggerMock;
    private readonly Mock<ITokenStore> _tokenStoreMock;
    private readonly Mock<CustomAuthStateProvider> _authStateProviderMock;
    private readonly Mock<IRegistrationTokenStore> _registrationTokenStoreMock;
    private readonly MembershipService _sut;

    public MemberServiceCleanupTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("https://localhost:5001/")
        };

        _alertServiceMock = new Mock<IAlertService>();
        _loggerMock = new Mock<ILogger<MembershipService>>();
        _tokenStoreMock = new Mock<ITokenStore>();
        _authStateProviderMock = new Mock<CustomAuthStateProvider>(
            _tokenStoreMock.Object, Mock.Of<ILogger<CustomAuthStateProvider>>());
        _registrationTokenStoreMock = new Mock<IRegistrationTokenStore>();

        _sut = new MembershipService(
            _httpClient,
            _alertServiceMock.Object,
            _loggerMock.Object,
            _tokenStoreMock.Object
        );
    }

    public class MemberProfileServiceTests
    {
        private readonly Mock<HttpMessageHandler> handler = new();
        private readonly MemberService service;

        public MemberProfileServiceTests()
        {
            var client = new HttpClient(handler.Object) { BaseAddress = new Uri("https://localhost:5001/") };
            var tokens = new Mock<ITokenStore>();
            tokens.Setup(token => token.AccessToken).Returns("test-token");
            service = new MemberService(client, Mock.Of<IAlertService>(), Mock.Of<ILogger<MemberService>>(),
                tokens.Object, new Mock<CustomAuthStateProvider>(tokens.Object, Mock.Of<ILogger<CustomAuthStateProvider>>()).Object,
                Mock.Of<IRegistrationTokenStore>());
        }

        [Fact]
        public async Task ProfileRead_RetriesTemporaryFailureOnce()
        {
            var id = Guid.NewGuid();
            handler.Protected().SetupSequence<Task<HttpResponseMessage>>(
                    "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { Id = id }) });

            var (member, status) = await service.GetMemberProfileAsync(id, 1, 20, CancellationToken.None);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(id, member?.Id);
            VerifyRequests(2);
        }

        [Fact]
        public async Task ProfileRead_StopsAfterOneRetryWhenFailurePersists()
        {
            handler.Protected().SetupSequence<Task<HttpResponseMessage>>(
                    "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

            var (member, status) = await service.GetMemberProfileAsync(Guid.NewGuid(), 1, 20, CancellationToken.None);

            Assert.Null(member);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
            VerifyRequests(2);
        }

        [Theory]
        [InlineData(HttpStatusCode.NotFound)]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.InternalServerError)]
        public async Task ProfileRead_ReturnsNonRetryableStatusWithoutThrowing(HttpStatusCode status)
        {
            handler.Protected().Setup<Task<HttpResponseMessage>>(
                    "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(status));

            var result = await service.GetMemberProfileAsync(Guid.NewGuid(), 1, 20, CancellationToken.None);

            Assert.Null(result.Member);
            Assert.Equal(status, result.StatusCode);
            VerifyRequests(1);
        }

        [Fact]
        public async Task ProfileRead_DoesNotRetryBeforeRetryAfter()
        {
            using var busy = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            busy.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(5));
            handler.Protected().Setup<Task<HttpResponseMessage>>(
                    "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(busy);

            var result = await service.GetMemberProfileAsync(Guid.NewGuid(), 1, 20, CancellationToken.None);

            Assert.Equal(HttpStatusCode.ServiceUnavailable, result.StatusCode);
            VerifyRequests(1);
        }

        [Fact]
        public async Task ProfileRead_CancellationStopsRequestWithoutRetry()
        {
            handler.Protected().Setup<Task<HttpResponseMessage>>(
                    "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Returns(async (HttpRequestMessage request, CancellationToken token) =>
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, token);
                    return new HttpResponseMessage(HttpStatusCode.OK);
                });
            using var cancellation = new CancellationTokenSource();
            var request = service.GetMemberProfileAsync(Guid.NewGuid(), 1, 20, cancellation.Token);
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
            VerifyRequests(1);
        }

        [Fact]
        public async Task ProfileRead_CancellationDuringBackoffPreventsRetry()
        {
            handler.Protected().Setup<Task<HttpResponseMessage>>(
                    "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            using var cancellation = new CancellationTokenSource();
            var request = service.GetMemberProfileAsync(Guid.NewGuid(), 1, 20, cancellation.Token);
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
            VerifyRequests(1);
        }

        [Fact]
        public async Task ProfileUpdate_ServerRejectionIsNotReportedAsSuccessOrRetried()
        {
            handler.Protected().Setup<Task<HttpResponseMessage>>(
                    "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.Conflict));

            var status = await service.UpdateMemberDetails(new MemberUpdateDto { Id = Guid.NewGuid() });

            Assert.Equal(HttpStatusCode.Conflict, status);
            VerifyRequests(1);
        }

        private void VerifyRequests(int count) => handler.Protected().Verify(
            "SendAsync", Times.Exactly(count), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task UpdateContributionStatus_WhenServerRejectsPayment_ThrowsInsteadOfReportingSuccess()
    {
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.Conflict));
        var service = new MemberService(_httpClient, _alertServiceMock.Object,
            Mock.Of<ILogger<MemberService>>(), _tokenStoreMock.Object,
            _authStateProviderMock.Object, _registrationTokenStoreMock.Object);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            service.UpdateContributionStatusAsync(new UpdateUnpaidMemberContributionStatusDto()));
        _alertServiceMock.Verify(x => x.ShowAlert("Unable to confirm the contribution update."), Times.Once);
    }

    [Fact]
    public async Task CleanupUnpaidMembershipsAsync_WithValidToken_ReturnsRemovedCount()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        var expectedRemovedCount = 3;
        var accessToken = "valid-token";

        _tokenStoreMock.Setup(x => x.AccessToken).Returns(accessToken);

        var responseContent = new { removedCount = expectedRemovedCount };
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(responseContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri!.ToString().Contains($"api/v1/memberships/{memberId}/cleanup-unpaid-memberships")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _sut.CleanupUnpaidMembershipsAsync(memberId);

        // Assert
        result.Should().Be(expectedRemovedCount);

        _httpMessageHandlerMock.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Headers.Authorization!.Scheme == "Bearer" &&
                req.Headers.Authorization.Parameter == accessToken),
            ItExpr.IsAny<CancellationToken>()
        );
    }

    [Fact]
    public async Task CleanupUnpaidMembershipsAsync_WhenNoUnpaidMemberships_ReturnsZero()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        _tokenStoreMock.Setup(x => x.AccessToken).Returns("valid-token");

        var responseContent = new { removedCount = 0, message = "No unpaid memberships found" };
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(responseContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _sut.CleanupUnpaidMembershipsAsync(memberId);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task CleanupUnpaidMembershipsAsync_WhenUnauthorized_ReturnsZero()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        _tokenStoreMock.Setup(x => x.AccessToken).Returns("invalid-token");

        var httpResponse = new HttpResponseMessage(HttpStatusCode.Unauthorized);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _sut.CleanupUnpaidMembershipsAsync(memberId);

        // Assert
        result.Should().Be(0);
        _alertServiceMock.Verify(x => x.ShowAlert("401 Unauthorized."), Times.Once);
    }

    [Fact]
    public async Task CleanupUnpaidMembershipsAsync_WhenServerError_ReturnsZeroAndLogsError()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        _tokenStoreMock.Setup(x => x.AccessToken).Returns("valid-token");

        var httpResponse = new HttpResponseMessage(HttpStatusCode.InternalServerError);

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);

        // Act
        var result = await _sut.CleanupUnpaidMembershipsAsync(memberId);

        // Assert
        result.Should().Be(0);
        _alertServiceMock.Verify(x => x.ShowAlert("500 Internal Server Error."), Times.Once);
    }

    [Fact]
    public async Task CleanupUnpaidMembershipsAsync_WhenExceptionThrown_ReturnsZeroAndLogsError()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        _tokenStoreMock.Setup(x => x.AccessToken).Returns("valid-token");

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _sut.CleanupUnpaidMembershipsAsync(memberId);

        // Assert
        result.Should().Be(0);

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error cleaning up unpaid memberships")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}