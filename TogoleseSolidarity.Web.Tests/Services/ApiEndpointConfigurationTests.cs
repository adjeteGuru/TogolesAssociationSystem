using System.Net;
using System.Text;
using System.Text.Json;
using TogoleseSolidarity.Web;
using TogoleseSolidarity.Web.Tests.Components;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Services;

public class ApiEndpointConfigurationTests
{
    [Theory]
    [InlineData(true, "https://localhost:7203/")]
    [InlineData(false, "https://togosolidarityapi-htbhg6ahehb8a5h7.centralindia-01.azurewebsites.net/")]
    public async Task MissingOrNullSetting_PreservesExistingDefaults(bool development, string expected)
    {
        foreach (var response in new[]
        {
            Response(HttpStatusCode.OK, "{\"ApiBaseUrl\":null}"),
            Response(HttpStatusCode.OK, "{}"),
            Response(HttpStatusCode.NotFound, "")
        })
        {
            using var client = Client(_ => response);
            Assert.Equal(expected, (await ApiEndpointConfiguration.LoadAsync(client, development)).AbsoluteUri);
        }
    }

    [Fact]
    public async Task PublicFile_IsFetchedFromSiteBaseAndCanChangeBetweenPageLoads()
    {
        var json = "{\"ApiBaseUrl\":\"https://first-api.example.test\"}";
        var requests = new List<Uri>();
        using var client = Client(request =>
        {
            requests.Add(request.RequestUri!);
            return Response(HttpStatusCode.OK, json);
        });

        var first = await ApiEndpointConfiguration.LoadAsync(client, false);
        json = "{\"ApiBaseUrl\":\"https://second-api.example.test:8443/\"}";
        var second = await ApiEndpointConfiguration.LoadAsync(client, false);

        Assert.Equal("https://first-api.example.test/", first.AbsoluteUri);
        Assert.Equal("https://second-api.example.test:8443/", second.AbsoluteUri);
        Assert.All(requests, uri => Assert.Equal("https://frontend.example.test/site/api-config.json", uri.AbsoluteUri));
        Assert.Equal(2, requests.Count);
    }

    [Fact]
    public async Task CommunityConfiguration_UsesItsApiWhenPublicOverrideIsAbsent()
    {
        var community = TestCommunitySettings.Togo() with
        {
            UseTogoContent = false,
            ApiBaseAddress = new Uri("https://ghana-api.example.test/")
        };
        using var client = Client(_ => Response(HttpStatusCode.OK, "{\"ApiBaseUrl\":null}"));

        var result = await ApiEndpointConfiguration.ApplyCommunityAsync(client, community, false);

        Assert.Equal(community.ApiBaseAddress, result.ApiBaseAddress);
    }

    [Fact]
    public async Task CustomCommunity_RejectsPublicOverrideForAnotherApi()
    {
        var community = TestCommunitySettings.Togo() with
        {
            UseTogoContent = false,
            ApiBaseAddress = new Uri("https://ghana-api.example.test/")
        };
        using var client = Client(_ => Response(HttpStatusCode.OK, "{\"ApiBaseUrl\":\"https://other-api.example.test\"}"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ApiEndpointConfiguration.ApplyCommunityAsync(client, community, false));
    }

    [Fact]
    public async Task TogoCommunity_AllowsExistingPublicApiOverride()
    {
        var community = TestCommunitySettings.Togo();
        using var client = Client(_ => Response(HttpStatusCode.OK, "{\"ApiBaseUrl\":\"https://trial-api.example.test\"}"));

        var result = await ApiEndpointConfiguration.ApplyCommunityAsync(client, community, false);

        Assert.Equal("https://trial-api.example.test/", result.ApiBaseAddress.AbsoluteUri);
    }

    [Theory]
    [InlineData("http://api.example.test")]
    [InlineData("/api")]
    [InlineData("not a url")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ftp://api.example.test")]
    [InlineData("https://user:password@api.example.test")]
    [InlineData("https://api.example.test/v1")]
    [InlineData("https://api.example.test/?token=secret")]
    [InlineData("https://api.example.test/#fragment")]
    public void Production_RejectsInvalidOrUnsafeOrigins(string url)
    {
        Assert.Throws<InvalidOperationException>(() => ApiEndpointConfiguration.Resolve(url, false));
    }

    [Fact]
    public void Development_AllowsHttpOriginButNotOtherSchemes()
    {
        Assert.Equal("http://localhost:8080/", ApiEndpointConfiguration.Resolve("http://localhost:8080", true).AbsoluteUri);
        Assert.Throws<InvalidOperationException>(() => ApiEndpointConfiguration.Resolve("ftp://localhost", true));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{\"ApiBaseUrl\":42}")]
    [InlineData("{\"ApiBaseUrl\":\"http://insecure.example.test\"}")]
    public async Task InvalidPublicConfiguration_FailsRatherThanSilentlyUsingDefault(string json)
    {
        using var client = Client(_ => Response(HttpStatusCode.OK, json));
        await Assert.ThrowsAsync<InvalidOperationException>(() => ApiEndpointConfiguration.LoadAsync(client, false));
    }

    [Fact]
    public async Task MalformedJson_AndServerErrors_FailStartup()
    {
        using var invalidJson = Client(_ => Response(HttpStatusCode.OK, "not json"));
        using var serverError = Client(_ => Response(HttpStatusCode.InternalServerError, ""));
        await Assert.ThrowsAnyAsync<JsonException>(() => ApiEndpointConfiguration.LoadAsync(invalidJson, false));
        await Assert.ThrowsAsync<HttpRequestException>(() => ApiEndpointConfiguration.LoadAsync(serverError, false));
    }

    private static HttpResponseMessage Response(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpClient Client(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new StubHandler(respond)) { BaseAddress = new Uri("https://frontend.example.test/site/") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}