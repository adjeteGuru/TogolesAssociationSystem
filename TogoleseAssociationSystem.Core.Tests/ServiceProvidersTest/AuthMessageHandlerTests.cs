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

public class AuthMessageHandlerTests
{
    private readonly Mock<ITokenStore> _tokenStoreMock = new();
    private readonly Mock<IHttpClientFactory> _httpFactoryMock = new();
    private readonly Mock<ITokenRefreshCoordinator> _refreshCoordinatorMock = new();
    private readonly Mock<ILogger<AuthMessageHandler>> _loggerMock = new();
    private readonly Mock<ILogger<CustomAuthStateProvider>> _authLoggerMock = new();
    private readonly CustomAuthStateProvider _customAuthStateProvider;
    private readonly string secretKey = "8e97b7a9c4a3a42dc4e220be59d1d953e1cf13f4d6aa557334ce87c2b1812ed5";

    public AuthMessageHandlerTests()
    {
        _customAuthStateProvider =
            new CustomAuthStateProvider(
                _tokenStoreMock.Object,
                _authLoggerMock.Object);
    }

    [Fact]
    public async Task Expired_AccessToken_Should_Refresh_And_Update_TokenStore()
    {
        // Arrange

        Guid memberId = Guid.NewGuid();

        string expiredToken = GenerateExpiredJwt(Guid.NewGuid());
        string newAccessToken =  GenerateJwtToken(memberId);

        LoginResponse refreshResponse = new()
        {
            AccessToken = newAccessToken,
            RefreshToken = "new-refresh-token"
        };

        _tokenStoreMock
            .SetupGet(x => x.AccessToken)
            .Returns(expiredToken);

        _tokenStoreMock
            .Setup(x => x.GetRefreshTokenAsync())
            .ReturnsAsync("current-refresh-token");

        CustomAuthStateProvider authProvider =
            new CustomAuthStateProvider(
                _tokenStoreMock.Object,
                _authLoggerMock.Object);

        CustomAuthStateProvider authStateProvider = new CustomAuthStateProvider(_tokenStoreMock.Object, _authLoggerMock.Object);

        // Fake refresh endpoint
        RefreshResponseHandler refreshHandler = new RefreshResponseHandler(refreshResponse);

        HttpClient authClient = new(refreshHandler)
        {
            BaseAddress = new Uri("https://localhost/")
        };

        _httpFactoryMock.Setup(x => x.CreateClient("TogoleseSolidarity.AuthAPI")).Returns(authClient);

        _refreshCoordinatorMock.Setup(x => x.RefreshAsync(It.IsAny<Func<Task<string?>>>()))
            .Returns<Func<Task<string?>>>(f => f());

        AuthMessageHandler sut = new AuthMessageHandler(
        _httpFactoryMock.Object,
        _tokenStoreMock.Object,
        _customAuthStateProvider,
        _refreshCoordinatorMock.Object,
        _loggerMock.Object);

        sut.InnerHandler = new SuccessHandler();

        HttpRequestMessage request =
            new(HttpMethod.Get,
                "https://localhost/api/test");

        // Act
        using HttpMessageInvoker invoker = new HttpMessageInvoker(sut);
        await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        using (new AssertionScope())
        {
            _tokenStoreMock.Verify(
                x => x.SetAsync(
                    newAccessToken,
                    "new-refresh-token"),
                Times.Once);

            _tokenStoreMock.Verify(
                x => x.GetRefreshTokenAsync(),
                Times.Once);

            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);

            Assert.NotNull(request.Headers.Authorization?.Parameter);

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

    private string GenerateExpiredJwt(Guid memberId)
    {
        JwtSecurityTokenHandler tokenHandler = new();

        byte[] key = Encoding.ASCII.GetBytes(secretKey);

        SecurityTokenDescriptor descriptor = new()
        {
            Subject = new ClaimsIdentity(new[]
            {
            new Claim("sub", memberId.ToString())
        }),
            NotBefore = DateTime.UtcNow.AddHours(-2),
            Expires = DateTime.UtcNow.AddHours(-1),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256)
        };

        SecurityToken token = tokenHandler.CreateToken(descriptor);

        return tokenHandler.WriteToken(token);
    }

    private sealed class SuccessHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK));
        }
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
}
