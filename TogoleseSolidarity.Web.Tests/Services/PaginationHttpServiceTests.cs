using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Services;

public class PaginationHttpServiceTests
{
    private static readonly Guid MemberId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CampaignId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private readonly Mock<IAlertService> _alerts = new();
    private readonly Mock<ITokenStore> _tokens = new();
    private readonly Mock<IRegistrationTokenStore> _registrationTokens = new();

    public PaginationHttpServiceTests() => _tokens.SetupGet(x => x.AccessToken).Returns("test-token");

    [Fact]
    public async Task CampaignMembers_TwoPages_ParsePreservedCollectionsAndIndependentHeaders()
    {
        using var handler = new QueueHandler(
            JsonResponse(CampaignJson("Paid One", "Unpaid One", 101),
                ("X-Paid-Total-Count", "3"), ("X-Paid-Page-Number", "1"), ("X-Paid-Page-Size", "1"), ("X-Paid-Total-Pages", "3"),
                ("X-Unpaid-Total-Count", "4"), ("X-Unpaid-Page-Number", "2"), ("X-Unpaid-Page-Size", "2"), ("X-Unpaid-Total-Pages", "2")),
            JsonResponse(CampaignJson("Paid Two", "Unpaid Two", 202),
                ("X-Paid-Total-Count", "3"), ("X-Paid-Page-Number", "2"), ("X-Paid-Page-Size", "1"), ("X-Paid-Total-Pages", "3"),
                ("X-Unpaid-Total-Count", "4"), ("X-Unpaid-Page-Number", "1"), ("X-Unpaid-Page-Size", "2"), ("X-Unpaid-Total-Pages", "2")));
        using var client = Client(handler);
        var service = MemberClient(client);

        var first = await service.GetCampaignMembersAsync(CampaignId, 1, 1, 2, 2);
        var second = await service.GetCampaignMembersAsync(CampaignId, 2, 1, 1, 2, true);

        Assert.Equal("Paid One", Assert.Single(first.PaidMembers).FirstName);
        Assert.Equal(101, Assert.Single(Assert.Single(first.PaidMembers).Memberships)!.Amount);
        Assert.Equal("Unpaid One", Assert.Single(first.UnpaidMembers).FirstName);
        Assert.Equal(303m, first.TotalAmount);
        Assert.Equal((3, 1, 1, 3), (first.PaidTotalCount, first.PaidCurrentPage, first.PaidPageSize, first.PaidTotalPages));
        Assert.Equal((4, 2, 2, 2), (first.UnpaidTotalCount, first.UnpaidCurrentPage, first.UnpaidPageSize, first.UnpaidTotalPages));
        Assert.Equal("Paid Two", Assert.Single(second.PaidMembers).FirstName);
        Assert.Equal(202, Assert.Single(Assert.Single(second.PaidMembers).Memberships)!.Amount);
        Assert.Equal("Unpaid Two", Assert.Single(second.UnpaidMembers).FirstName);
        Assert.Equal((3, 2, 1, 3), (second.PaidTotalCount, second.PaidCurrentPage, second.PaidPageSize, second.PaidTotalPages));
        Assert.Equal((4, 1, 2, 2), (second.UnpaidTotalCount, second.UnpaidCurrentPage, second.UnpaidPageSize, second.UnpaidTotalPages));
        Assert.Equal($"/api/v1/members/campaigns/{CampaignId}/paid-unpaid-members?paidPageNumber=1&paidPageSize=1&unpaidPageNumber=2&unpaidPageSize=2&bypassCache=False", handler.Requests[0].PathAndQuery);
        Assert.Equal($"/api/v1/members/campaigns/{CampaignId}/paid-unpaid-members?paidPageNumber=2&paidPageSize=1&unpaidPageNumber=1&unpaidPageSize=2&bypassCache=True", handler.Requests[1].PathAndQuery);
        Assert.All(handler.Requests, request => Assert.Equal("Bearer test-token", request.Authorization));
        _alerts.Verify(x => x.ShowAlert(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task MemberDetail_TwoPages_ParsePreservedMembershipsAndHeaders()
    {
        using var handler = new QueueHandler(
            JsonResponse(MemberJson(101), ("X-Total-Count", "3"), ("X-Page-Number", "1"), ("X-Page-Size", "1"), ("X-Total-Pages", "3")),
            JsonResponse(MemberJson(202), ("X-Total-Count", "3"), ("X-Page-Number", "2"), ("X-Page-Size", "1"), ("X-Total-Pages", "3")));
        using var client = Client(handler);
        var service = MemberClient(client);

        var first = await service.GetMemberByIdAsync(MemberId, 1, 1);
        var second = await service.GetMemberByIdAsync(MemberId, 2, 1);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(MemberId, first.Id);
        Assert.Equal(303m, first.TotalContributions);
        Assert.Equal(101, Assert.Single(first.Memberships)!.Amount);
        Assert.Equal(202, Assert.Single(second.Memberships)!.Amount);
        Assert.Equal((3, 1, 1, 3), (first.TotalContributionsCount, first.CurrentPage, first.PageSize, first.TotalPages));
        Assert.Equal((3, 2, 1, 3), (second.TotalContributionsCount, second.CurrentPage, second.PageSize, second.TotalPages));
        Assert.Equal($"/api/v1/members/{MemberId}?excludeZeroAmounts=true&includeTotals=true&pageNumber=1&pageSize=1", handler.Requests[0].PathAndQuery);
        Assert.Equal($"/api/v1/members/{MemberId}?excludeZeroAmounts=true&includeTotals=true&pageNumber=2&pageSize=1", handler.Requests[1].PathAndQuery);
        _alerts.Verify(x => x.ShowAlert(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UnpaidHistory_TwoPages_ParseRootAndNestedPreservedCollections()
    {
        using var handler = new QueueHandler(
            JsonResponse(HistoryJson("First"), ("X-Total-Count", "3"), ("X-Page-Number", "1"), ("X-Page-Size", "1"), ("X-Total-Pages", "3")),
            JsonResponse(HistoryJson("Second"), ("X-Total-Count", "3"), ("X-Page-Number", "2"), ("X-Page-Size", "1"), ("X-Total-Pages", "3")));
        using var client = Client(handler);
        var service = CampaignClient(client);

        var first = Assert.Single(await service.GetUnpaidMembersGroupedByCampaignAsync("A & B", false, 1, 1));
        var second = Assert.Single(await service.GetUnpaidMembersGroupedByCampaignAsync("A & B", true, 2, 1));

        Assert.Equal("First", first.CampaignName);
        Assert.Equal("Second", second.CampaignName);
        Assert.Equal("Ada", Assert.Single(first.Members).FirstName);
        Assert.Equal(101, Assert.Single(Assert.Single(first.Members).Memberships)!.Amount);
        Assert.Equal((3, 1, 1, 3), (first.TotalCampaigns, first.CurrentPage, first.PageSize, first.TotalPages));
        Assert.Equal((3, 2, 1, 3), (second.TotalCampaigns, second.CurrentPage, second.PageSize, second.TotalPages));
        Assert.Equal("/api/v1/campaigns/unpaid-grouped?searchLastName=A%20%26%20B&pageNumber=1&pageSize=1", handler.Requests[0].PathAndQuery);
        Assert.Matches(@"^/api/v1/campaigns/unpaid-grouped\?searchLastName=A%20%26%20B&pageNumber=2&pageSize=1&_t=\d+$", handler.Requests[1].PathAndQuery);
        Assert.All(handler.Requests, request => Assert.Equal("Bearer test-token", request.Authorization));
        _alerts.Verify(x => x.ShowAlert(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Services_UseServerNormalizedPageMetadata()
    {
        using var handler = new QueueHandler(
            JsonResponse(MemberJson(101), ("X-Total-Count", "101"), ("X-Page-Number", "1"), ("X-Page-Size", "100"), ("X-Total-Pages", "2")),
            JsonResponse(CampaignJson("Paid", "Unpaid", 101),
                ("X-Paid-Total-Count", "101"), ("X-Paid-Page-Number", "1"), ("X-Paid-Page-Size", "100"), ("X-Paid-Total-Pages", "2"),
                ("X-Unpaid-Total-Count", "2"), ("X-Unpaid-Page-Number", "1"), ("X-Unpaid-Page-Size", "100"), ("X-Unpaid-Total-Pages", "1")),
            JsonResponse(HistoryJson("First"), ("X-Total-Count", "101"), ("X-Page-Number", "1"), ("X-Page-Size", "100"), ("X-Total-Pages", "2")));
        using var client = Client(handler);

        var member = await MemberClient(client).GetMemberByIdAsync(MemberId, 0, 101);
        var campaign = await MemberClient(client).GetCampaignMembersAsync(CampaignId, 0, 101, 0, 101);
        var history = Assert.Single(await CampaignClient(client).GetUnpaidMembersGroupedByCampaignAsync(null, false, 0, 101));

        Assert.NotNull(member);
        Assert.Equal((1, 100), (member.CurrentPage, member.PageSize));
        Assert.Equal((1, 100, 1, 100), (campaign.PaidCurrentPage, campaign.PaidPageSize, campaign.UnpaidCurrentPage, campaign.UnpaidPageSize));
        Assert.Equal((1, 100), (history.CurrentPage, history.PageSize));
    }

    [Fact]
    public async Task MissingOrInvalidMetadata_FallsBackToRequestedPageAndEmptyCollections()
    {
        using var handler = new QueueHandler(
            JsonResponse(MemberJson(101), ("X-Page-Number", "invalid")),
            JsonResponse(CampaignJson("Paid", "Unpaid", 101), ("X-Paid-Page-Size", "invalid")),
            JsonResponse(HistoryJson("First"), ("X-Total-Pages", "invalid")),
            JsonResponse("{\"$id\":\"1\",\"$values\":[]}"));
        using var client = Client(handler);

        var member = await MemberClient(client).GetMemberByIdAsync(MemberId, 2, 7);
        var campaign = await MemberClient(client).GetCampaignMembersAsync(CampaignId, 2, 7, 3, 8);
        var history = Assert.Single(await CampaignClient(client).GetUnpaidMembersGroupedByCampaignAsync(null, false, 2, 7));
        var empty = await CampaignClient(client).GetUnpaidMembersGroupedByCampaignAsync(null, false, 4, 7);

        Assert.NotNull(member);
        Assert.Equal((2, 7, 0), (member.CurrentPage, member.PageSize, member.TotalPages));
        Assert.Equal((2, 7, 3, 8), (campaign.PaidCurrentPage, campaign.PaidPageSize, campaign.UnpaidCurrentPage, campaign.UnpaidPageSize));
        Assert.Equal((2, 7, 0), (history.CurrentPage, history.PageSize, history.TotalPages));
        Assert.Empty(empty);
    }

    private MemberService MemberClient(HttpClient client) => new(client, _alerts.Object,
        NullLogger<MemberService>.Instance, _tokens.Object,
        new CustomAuthStateProvider(_tokens.Object, NullLogger<CustomAuthStateProvider>.Instance), _registrationTokens.Object);

    private CampaignService CampaignClient(HttpClient client) => new(client, NullLogger<CampaignService>.Instance, _tokens.Object, _alerts.Object);
    private static HttpClient Client(QueueHandler handler) => new(handler) { BaseAddress = new Uri("https://example.test/") };

    private static HttpResponseMessage JsonResponse(string json, params (string Name, string Value)[] headers)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        foreach (var (name, value) in headers) response.Headers.Add(name, value);
        return response;
    }

    private static string MemberJson(int amount) => $$$$"""
        {"$id":"1","id":"{{{{MemberId}}}}","firstName":"Ada","lastName":"Doe","totalContributions":303,
         "memberships":{"$id":"2","$values":[{"$id":"3","amount":{{{{amount}}}},"campaignId":"{{{{CampaignId}}}}"}]},
         "claims":{"$id":"4","$values":[]}}
        """;

    private static string CampaignJson(string paid, string unpaid, int amount) => $$$$"""
        {"$id":"1","paidMembers":{"$id":"2","$values":[{"$id":"3","firstName":"{{{{paid}}}}",
         "memberships":{"$id":"4","$values":[{"$id":"5","amount":{{{{amount}}}}}]},"claims":{"$id":"6","$values":[]}}]},
         "unpaidMembers":{"$id":"7","$values":[{"$id":"8","firstName":"{{{{unpaid}}}}",
         "memberships":{"$id":"9","$values":[]},"claims":{"$id":"10","$values":[]}}]},"totalAmount":303}
        """;

    private static string HistoryJson(string name) => $$$$"""
        {"$id":"1","$values":[{"$id":"2","campaignId":"{{{{CampaignId}}}}","campaignName":"{{{{name}}}}","campaignAmount":15,
         "members":{"$id":"3","$values":[{"$id":"4","firstName":"Ada",
         "memberships":{"$id":"5","$values":[{"$id":"6","amount":101}]},"claims":{"$id":"7","$values":[]}}]}}]}
        """;

    private sealed class QueueHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);
        public List<(string PathAndQuery, string? Authorization)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Requests.Add((request.RequestUri!.PathAndQuery, request.Headers.Authorization?.ToString()));
            return Task.FromResult(_responses.Dequeue());
        }
    }
}