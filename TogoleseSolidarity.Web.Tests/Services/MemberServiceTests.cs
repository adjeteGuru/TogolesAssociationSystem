using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Xunit;

namespace TogoleseSolidarity.Core.Tests.ServiceProvidersTest;

public class MemberServiceCleanupTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Mock<IAlertService> _alertServiceMock;
    private readonly Mock<ILogger<MemberService>> _loggerMock;
    private readonly Mock<ITokenStore> _tokenStoreMock;
    private readonly Mock<CustomAuthStateProvider> _authStateProviderMock;
    private readonly Mock<IRegistrationTokenStore> _registrationTokenStoreMock;
    private readonly MemberService _sut;

    public MemberServiceCleanupTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("https://localhost:5001/")
        };
        
        _alertServiceMock = new Mock<IAlertService>();
        _loggerMock = new Mock<ILogger<MemberService>>();
        _tokenStoreMock = new Mock<ITokenStore>();
        _authStateProviderMock = new Mock<CustomAuthStateProvider>(
            _httpClient, _tokenStoreMock.Object);
        _registrationTokenStoreMock = new Mock<IRegistrationTokenStore>();

        _sut = new MemberService(
            _httpClient,
            _alertServiceMock.Object,
            _loggerMock.Object,
            _tokenStoreMock.Object,
            _authStateProviderMock.Object,
            _registrationTokenStoreMock.Object
        );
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
                    req.RequestUri!.ToString().Contains($"api/v1/members/{memberId}/cleanup-unpaid-memberships")),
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