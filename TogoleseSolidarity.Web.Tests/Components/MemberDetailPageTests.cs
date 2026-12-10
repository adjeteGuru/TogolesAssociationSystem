using AutoFixture;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class MemberDetailPageTests : BunitContext
{
    private readonly Mock<IMemberService> _memberServiceMock = new();
    private readonly Mock<IMembershipService> _membershipServiceMock = new();
    private readonly Mock<IAlertService> _alertServiceMock = new();
    private readonly Mock<ITokenStore> _tokenStoreMock = new();
    private readonly Mock<ILogger<CustomAuthStateProvider>> _mockLogger = new();
    private readonly Mock<AuthenticationStateProvider> _authProviderMock = new();
    private readonly Fixture _fixture = new();
    private readonly string secretKey = "8e97b7a9c4a3a42dc4e220be59d1d953e1cf13f4d6aa557334ce87c2b1812ed5";

    public MemberDetailPageTests()
    {
        // Register default mocks in the test DI so components can resolve their dependencies
        Services.AddSingleton(_memberServiceMock.Object);
        Services.AddSingleton(_membershipServiceMock.Object);
        Services.AddSingleton(_alertServiceMock.Object);
        // Ensure tests use Bunit's navigation manager so NavigateTo doesn't open a real browser
        Services.AddSingleton<NavigationManager>(sp => sp.GetRequiredService<BunitNavigationManager>());
    }


    [Fact]
    public void MemberDetail_Should_Not_Redirect_When_User_Is_Authenticated()
    {
        _authProviderMock.Setup(a => a.GetAuthenticationStateAsync())
            .ReturnsAsync(new AuthenticationState(
                new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                new Claim("sub", Guid.NewGuid().ToString())
                }, "jwt"))));

        Services.AddSingleton(_authProviderMock.Object);

        BunitNavigationManager navMan = Services.GetRequiredService<BunitNavigationManager>();

        _memberServiceMock
            .Setup(m => m.IsMemberRegistrationComplete(It.IsAny<Guid?>()))
            .ReturnsAsync((true, new MemberRead { Id = Guid.NewGuid() }));

        _membershipServiceMock
            .Setup(m => m.CleanupUnpaidMembershipsAsync(It.IsAny<Guid>()))
            .ReturnsAsync(0);

        // Act
        IRenderedComponent<MemberDetailComponent> component = Render<MemberDetailComponent>(parameters =>
            parameters.Add(p => p.Id, Guid.NewGuid()));

        // Assert
        Assert.DoesNotContain("/login", navMan.Uri);
    }

    [Fact]
    public void MemberDetail_Should_Redirect_When_User_Is_Not_Authenticated()
    {
        _authProviderMock
            .Setup(a => a.GetAuthenticationStateAsync())
            .ReturnsAsync(
                new AuthenticationState(
                    new ClaimsPrincipal(
                        new ClaimsIdentity())));

        Services.AddSingleton(
            _authProviderMock.Object);

        BunitNavigationManager navMan =
            Services.GetRequiredService<BunitNavigationManager>();

        Render<MemberDetailComponent>();

        Assert.Contains("/login", navMan.Uri);
    }

    //[Fact]
    //public async Task Expired_AccessToken_Should_Not_Clear_RefreshToken()
    //{
    //    // Arrange
    //    string expiredToken = GenerateExpiredJwt(Guid.NewGuid());

    //    _tokenStoreMock.SetupGet(x => x.AccessToken).Returns(expiredToken);

    //    CustomAuthStateProvider provider = new(_tokenStoreMock.Object, _mockLogger.Object);

    //    // Act
    //    await provider.GetAuthenticationStateAsync();

    //    // Assert
    //    _tokenStoreMock.Verify(x => x.Clear(), Times.Never);

    //    _tokenStoreMock.Verify(x => x.ClearAccessToken(), Times.Once);
    //}

    //[Fact]
    //public async Task Expired_Token_Should_Clear_Only_AccessToken()
    //{
    //    string expiredToken =
    //        GenerateExpiredJwt(Guid.NewGuid());

    //    _tokenStoreMock.SetupGet(x => x.AccessToken).Returns(expiredToken);

    //    CustomAuthStateProvider provider =new(_tokenStoreMock.Object, _mockLogger.Object);

    //    await provider.GetAuthenticationStateAsync();

    //    _tokenStoreMock.Verify(x => x.ClearAccessToken(), Times.Once);

    //    _tokenStoreMock.Verify(x => x.Clear(), Times.Never);
    //}

    //[Fact]
    //public async Task Expired_AccessToken_Should_Clear_Only_AccessToken()
    //{
    //    string expiredToken =
    //        GenerateExpiredJwt(Guid.NewGuid());

    //    _tokenStoreMock
    //        .SetupGet(x => x.AccessToken)
    //        .Returns(expiredToken);

    //    CustomAuthStateProvider provider =
    //        new(_tokenStoreMock.Object, _mockLogger.Object);

    //    await provider.GetAuthenticationStateAsync();

    //    _tokenStoreMock.Verify(
    //        x => x.ClearAccessToken(),
    //        Times.Once);

    //    _tokenStoreMock.Verify(
    //        x => x.Clear(),
    //        Times.Never);
    //}

    public class TestSuccessHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK));
        }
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
}
