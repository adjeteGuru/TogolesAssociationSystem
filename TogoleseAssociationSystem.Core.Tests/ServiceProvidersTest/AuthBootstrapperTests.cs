using FluentAssertions.Execution;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Moq;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using Xunit;

namespace TogoleseSolidarity.Core.Tests.ServiceProvidersTest;

public class AuthBootstrapperTests
{
    private readonly Mock<ITokenStore> _tokenStoreMock = new();
    private readonly Mock<IHttpClientFactory> _httpFactoryMock = new();
    private readonly Mock<ITokenRefreshCoordinator> _refreshCoordinatorMock = new();
    private readonly Mock<ILogger<AuthBootstrapper>> _loggerMock = new();
    private readonly Mock<ILogger<CustomAuthStateProvider>> _authLoggerMock = new();
    private readonly CustomAuthStateProvider _customAuthStateProvider;
    private readonly string secretKey = "8e97b7a9c4a3a42dc4e220be59d1d953e1cf13f4d6aa557334ce87c2b1812ed5";

    public AuthBootstrapperTests()
    {
        _customAuthStateProvider =
             new CustomAuthStateProvider(
             _tokenStoreMock.Object,
             _authLoggerMock.Object);
    }

    [Fact]
    public async Task InitializeAsync_Should_Refresh_When_RefreshToken_Exists()
    {
        // Arrange

        _tokenStoreMock
            .SetupGet(x => x.AccessToken)
            .Returns((string?)null);

        _tokenStoreMock
            .Setup(x => x.GetRefreshTokenAsync())
            .ReturnsAsync("refresh-token");

        string accessToken = GenerateJwtToken(Guid.NewGuid());

        LoginResponse refreshResponse = new()
        {
            AccessToken = accessToken,
            RefreshToken = "new-refresh-token"
        };

        RefreshResponseHandler refreshHandler =
            new(refreshResponse);

        HttpClient authClient = new(refreshHandler)
        {
            BaseAddress = new Uri("https://localhost/")
        };

        _httpFactoryMock
            .Setup(x => x.CreateClient("TogoleseSolidarity.AuthAPI"))
            .Returns(authClient);

        _httpFactoryMock
            .Setup(x => x.CreateClient("TogoleseSolidarity.AuthAPI"))
            .Returns(authClient);

        AuthBootstrapper sut = new AuthBootstrapper(
            _tokenStoreMock.Object,
            _httpFactoryMock.Object,
            _customAuthStateProvider,
            _loggerMock.Object);

        // Act
        await sut.InitializeAsync();

        // Assert

        using (new AssertionScope())
        {
            _httpFactoryMock.Verify(
                x => x.CreateClient("TogoleseSolidarity.AuthAPI"),
                Times.Once);

            _loggerMock.Verify(
                 x => x.Log(
                     LogLevel.Error,
                     It.IsAny<EventId>(),
                     It.IsAny<It.IsAnyType>(),
                     It.IsAny<Exception>(),
                     It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                 Times.Never);

            _tokenStoreMock.Verify(
                x => x.GetRefreshTokenAsync(),
                Times.Once);

            _tokenStoreMock.Verify(
                x => x.SetAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Once);   

        }            
    }

    [Fact]
    public async Task InitializeAsync_Should_Do_Nothing_When_No_RefreshToken_Exists()
    {
        _tokenStoreMock
            .SetupGet(x => x.AccessToken)
            .Returns((string?)null);

        _tokenStoreMock
            .Setup(x => x.GetRefreshTokenAsync())
            .ReturnsAsync((string?)null);

        AuthBootstrapper sut = new AuthBootstrapper(
            _tokenStoreMock.Object,
            _httpFactoryMock.Object,
            _customAuthStateProvider,
            _loggerMock.Object);

        await sut.InitializeAsync();

        _httpFactoryMock.Verify(
            x => x.CreateClient(It.IsAny<string>()),
            Times.Never);

        _tokenStoreMock.Verify(
            x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task InitializeAsync_Should_Store_Refreshed_Tokens()
    {
        _tokenStoreMock
           .SetupGet(x => x.AccessToken)
           .Returns((string?)null);

        _tokenStoreMock
            .Setup(x => x.GetRefreshTokenAsync())
            .ReturnsAsync("refresh-token");

        string accessToken = GenerateJwtToken(Guid.NewGuid());

        LoginResponse refreshResponse = new()
        {
            AccessToken = accessToken,
            RefreshToken = "new-refresh-token"
        };

        RefreshResponseHandler refreshHandler =
            new(refreshResponse);

        HttpClient authClient = new(refreshHandler)
        {
            BaseAddress = new Uri("https://localhost/")
        };

        _httpFactoryMock
            .Setup(x => x.CreateClient("TogoleseSolidarity.AuthAPI"))
            .Returns(authClient);

        AuthBootstrapper sut = new AuthBootstrapper(
           _tokenStoreMock.Object,
           _httpFactoryMock.Object,
           _customAuthStateProvider,
           _loggerMock.Object);

        await sut.InitializeAsync();

        _tokenStoreMock.Verify(
            x => x.SetAsync(
                accessToken,
                "new-refresh-token"),
            Times.Once);
    }

    private sealed class RefreshResponseHandler : HttpMessageHandler
    {
        private readonly LoginResponse _response;

        public RefreshResponseHandler(LoginResponse response)
        {
            _response = response;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            HttpResponseMessage response =
                new(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(_response)
                };

            return Task.FromResult(response);
        }
    }

    private string GenerateJwtToken(Guid memberId)
    {
        JwtSecurityTokenHandler tokenHandler = new JwtSecurityTokenHandler();
        byte[] key = Encoding.ASCII.GetBytes(secretKey);
        SecurityTokenDescriptor tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[] { new Claim("sub", memberId.ToString()) }),
            Expires = DateTime.UtcNow.AddMinutes(1),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };
        SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
