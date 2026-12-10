using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Newtonsoft.Json;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Services;

public class PaginationFailurePropagationTests
{
    private const string Secret = "secret-token-and-response-content";

    [Theory]
    [InlineData(false, HttpStatusCode.InternalServerError)]
    [InlineData(true, HttpStatusCode.InternalServerError)]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Unauthorized)]
    public async Task HttpFailure_ThrowsStatusAndDoesNotExposeResponse(bool history, HttpStatusCode status)
    {
        var fixture = new Fixture(_ => Task.FromResult(new HttpResponseMessage(status)
        {
            ReasonPhrase = Secret,
            Content = new StringContent(Secret)
        }));
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Load(history));
        Assert.Equal(status, ex.StatusCode);
        Assert.DoesNotContain(Secret, ex.Message);
        Assert.Single(fixture.Alerts);
        Assert.DoesNotContain(Secret, string.Join(" ", fixture.Alerts.Concat(fixture.Logs)));
        if (status == HttpStatusCode.Unauthorized) Assert.Equal("401 Unauthorized.", fixture.Alerts[0]);
    }

    [Theory]
    [InlineData(false, "null")]
    [InlineData(true, "null")]
    [InlineData(false, "{broken-secret-token-and-response-content")]
    [InlineData(true, "[broken-secret-token-and-response-content")]
    public async Task InvalidOrNullJson_ThrowsAndDoesNotLeakPayload(bool history, string body)
    {
        var fixture = new Fixture(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) }));
        await Assert.ThrowsAnyAsync<JsonException>(() => fixture.Load(history));
        Assert.Single(fixture.Alerts);
        Assert.DoesNotContain(Secret, string.Join(" ", fixture.Alerts.Concat(fixture.Logs)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TransportFailure_RethrowsOriginalWithoutLoggingItsMessage(bool history)
    {
        var failure = new HttpRequestException(Secret);
        var fixture = new Fixture(_ => Task.FromException<HttpResponseMessage>(failure));
        Assert.Same(failure, await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Load(history)));
        Assert.Single(fixture.Alerts);
        Assert.DoesNotContain(Secret, string.Join(" ", fixture.Alerts.Concat(fixture.Logs)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingAuth_StillLogsOutBeforeServicePropagatesUnauthorized(bool history)
    {
        var tokens = new Mock<ITokenStore>();
        tokens.Setup(t => t.ClearAsync()).Returns(Task.CompletedTask);
        var auth = new CustomAuthStateProvider(tokens.Object, NullLogger<CustomAuthStateProvider>.Instance);
        bool notified = false;
        auth.AuthenticationStateChanged += _ => notified = true;
        var coordinator = new Mock<ITokenRefreshCoordinator>();
        coordinator.Setup(c => c.RefreshAsync(It.IsAny<Func<Task<string?>>>() )).ReturnsAsync((string?)null);
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(new HttpClient());
        using var handler = new AuthMessageHandler(factory.Object, tokens.Object, auth, coordinator.Object, NullLogger<AuthMessageHandler>.Instance)
        {
            InnerHandler = new Handler(_ => throw new InvalidOperationException("Should not reach the API"))
        };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
        var alerts = new Mock<IAlertService>();
        Task Load() => history
            ? new CampaignService(client, NullLogger<CampaignService>.Instance, tokens.Object, alerts.Object).GetUnpaidMembersGroupedByCampaignAsync()
            : new MemberService(client, alerts.Object, NullLogger<MemberService>.Instance, tokens.Object, auth, Mock.Of<IRegistrationTokenStore>()).GetCampaignMembersAsync(Guid.NewGuid());
        var ex = await Assert.ThrowsAsync<HttpRequestException>(Load);
        Assert.Equal(HttpStatusCode.Unauthorized, ex.StatusCode);
        tokens.Verify(t => t.ClearAsync(), Times.Once);
        Assert.True(notified);
        alerts.Verify(a => a.ShowAlert("401 Unauthorized."), Times.Once);
    }

    private sealed class Fixture
    {
        private readonly MemberService _members;
        private readonly CampaignService _campaigns;
        public List<string> Alerts { get; } = [];
        public List<string> Logs { get; } = [];

        public Fixture(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        {
            var client = new HttpClient(new Handler(send)) { BaseAddress = new Uri("https://example.test/") };
            var alerts = new Mock<IAlertService>();
            alerts.Setup(a => a.ShowAlert(It.IsAny<string>())).Callback<string>(Alerts.Add);
            var tokens = new Mock<ITokenStore>();
            tokens.SetupGet(t => t.AccessToken).Returns(Secret);
            var auth = new CustomAuthStateProvider(tokens.Object, NullLogger<CustomAuthStateProvider>.Instance);
            _members = new MemberService(client, alerts.Object, new CaptureLogger<MemberService>(Logs), tokens.Object, auth, Mock.Of<IRegistrationTokenStore>());
            _campaigns = new CampaignService(client, new CaptureLogger<CampaignService>(Logs), tokens.Object, alerts.Object);
        }

        public async Task Load(bool history)
        {
            if (history) await _campaigns.GetUnpaidMembersGroupedByCampaignAsync("private search", false, 2, 20);
            else await _members.GetCampaignMembersAsync(Guid.NewGuid(), 2, 20, 1, 20);
        }
    }

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }

    private sealed class CaptureLogger<T>(List<string> logs) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            logs.Add(formatter(state, exception));
            if (exception != null) logs.Add(exception.ToString());
        }
    }
}