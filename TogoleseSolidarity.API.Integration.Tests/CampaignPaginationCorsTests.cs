using System.Text;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TogoleseSolidarity.API.Integration.Tests;

[Collection("Administrator environment")]
public class CampaignPaginationCorsTests
{
    [Theory]
    [InlineData("https://togosolidaritystatic.z29.web.core.windows.net", true)]
    [InlineData("https://untrusted.example", false)]
    public async Task CampaignResponse_ExposesPaginationHeadersOnlyToAllowedOrigins(string origin, bool allowed)
    {
        string[] keys = ["ConnectionStrings__WebConnectionString", "JwtOptions__SigningkeySecret", "JwtOptions__Issuer", "JwtOptions__Audience"];
        var original = keys.ToDictionary(key => key, Environment.GetEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(keys[0], "Server=unused;Database=unused;");
            Environment.SetEnvironmentVariable(keys[1], Convert.ToBase64String(Encoding.UTF8.GetBytes("test-only-signing-key-with-at-least-32-bytes")));
            Environment.SetEnvironmentVariable(keys[2], "integration-tests");
            Environment.SetEnvironmentVariable(keys[3], "integration-tests");
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
            using var client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/members/campaigns/{Guid.NewGuid()}/paid-unpaid-members");
            request.Headers.Add("Origin", origin);
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal(allowed, response.Headers.TryGetValues("Access-Control-Allow-Origin", out _));
            bool exposed = response.Headers.TryGetValues("Access-Control-Expose-Headers", out var values);
            Assert.Equal(allowed, exposed);
            if (allowed)
            {
                var headers = string.Join(",", values!).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                foreach (var header in new[]
                {
                    "X-Total-Count", "X-Page-Number", "X-Page-Size", "X-Total-Pages",
                    "X-Paid-Total-Count", "X-Paid-Page-Number", "X-Paid-Page-Size", "X-Paid-Total-Pages",
                    "X-Unpaid-Total-Count", "X-Unpaid-Page-Number", "X-Unpaid-Page-Size", "X-Unpaid-Total-Pages"
                })
                    Assert.Contains(headers, item => string.Equals(item, header, StringComparison.OrdinalIgnoreCase));
            }
        }
        finally
        {
            foreach (var pair in original) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
        }
    }
}
