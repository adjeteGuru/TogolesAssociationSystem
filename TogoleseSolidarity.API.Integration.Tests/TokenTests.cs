//namespace TogoleseSolidarity.API.Integration.Tests;

//public class TokenTests
//{
//    [Fact]
//    public async Task Should_Refresh_Expired_Token_On_App_Start()
//    {
//        // Arrange

//        tokenStore.AccessToken.Returns(
//            ExpiredJwt());

//        tokenStore.GetRefreshTokenAsync()
//                  .Returns(
//                      "valid-refresh");

//        refreshApi.RefreshAsync(
//            "valid-refresh")
//            .Returns(
//                SuccessfulRefreshResponse());

//        // Act

//        await bootstrapper.InitializeAsync();

//        // Assert

//        authProvider.Received(1)
//            .NotifyUserAuthentication(
//                Arg.Any<string>());
//    }
//}
