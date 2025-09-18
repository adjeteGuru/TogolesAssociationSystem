namespace TogoleseSolidarity.SystemsTests.Configurations.Routes;

public static class Routes
{
    //public const string BaseRoute = "https://localhost:5001";
    private const string BaseRoute = "";

    public static class Members
    {
        public const string BaseMembersRoute = Routes.BaseRoute + "/api/member";
        public static string GetMemberById(Guid id) => $"{BaseMembersRoute}/{id}";
        public static string GetMembers(int pageNumber, int pageSize, string? filter = null) => $"{BaseMembersRoute}?filter={filter}&pageNumber={pageNumber}&pageSize={pageSize}";
    }//await httpClient.GetAsync($"{RequestUri}?filter={filter}&currentPage={currentPage}&itemsPerPage={itemsPerPage}");

    public static class Claims
    {
        public const string BaseClaimsRoute = Routes.BaseRoute + "/api/claim";
        public static string GetClaimById(Guid id) => $"{BaseClaimsRoute}/{id}";
        public static string GetClaims(int pageSize, int pageNumber) => $"{BaseClaimsRoute}?pageNumber={pageNumber}&pageSize={pageSize}";
    }

    public static class Contributions
    {
        public const string BaseContributionsRoute = Routes.BaseRoute + "/api/contribution";
        public static string GetContributionById(Guid id) => $"{BaseContributionsRoute}/{id}";
        public static string GetContributions(int pageSize, int pageNumber) => $"{BaseContributionsRoute}?pageNumber={pageNumber}&pageSize={pageSize}";
    }

    public static class Auth
    {
        // Assumes AzureAdB2C configuration section contains "Instance", "Domain", "TenantId", "ClientId", "SignUpSignInPolicyId"
        // Example usage: Routes.Auth.GetB2CLoginUrl(configuration)
        public static string GetB2CLoginUrl(IConfiguration configuration)
        {
            var azureAdB2C = configuration.GetSection("AzureAdB2C");
            var instance = azureAdB2C["Instance"]?.TrimEnd('/');
            var domain = azureAdB2C["Domain"];
            var tenantId = azureAdB2C["TenantId"];
            var clientId = azureAdB2C["ClientId"];
            var policy = azureAdB2C["SignUpSignInPolicyId"];
            var redirectUri = azureAdB2C["RedirectUri"];

            // Example: https://<tenant>.b2clogin.com/<tenant>.onmicrosoft.com/<policy>/oauth2/v2.0/authorize?client_id=...&redirect_uri=...&response_type=id_token&scope=openid
            return $"{instance}/{tenantId}.onmicrosoft.com/{policy}/oauth2/v2.0/authorize?client_id={clientId}&redirect_uri={Uri.EscapeDataString(redirectUri)}&response_type=id_token&scope=openid";
        }

        public static string GetB2CRegisterUrl(IConfiguration configuration)
        {
            var azureAdB2C = configuration.GetSection("AzureAdB2C");
            var instance = azureAdB2C["Instance"]?.TrimEnd('/');
            var domain = azureAdB2C["Domain"];
            var tenantId = azureAdB2C["TenantId"];
            var clientId = azureAdB2C["ClientId"];
            var policy = azureAdB2C["SignUpPolicyId"];
            var redirectUri = azureAdB2C["RedirectUri"];

            return $"{instance}/{tenantId}.onmicrosoft.com/{policy}/oauth2/v2.0/authorize?client_id={clientId}&redirect_uri={Uri.EscapeDataString(redirectUri)}&response_type=id_token&scope=openid";
        }
    }
}
