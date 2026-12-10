using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public abstract class CampaignPaginationTests<TPage> : BunitContext where TPage : IComponent
{
    protected readonly Mock<ICampaignService> CampaignService = new();
    protected abstract string PaginationSelector { get; }
    protected abstract string CampaignNameSelector { get; }

    protected CampaignPaginationTests()
    {
        Services.AddSingleton(CampaignService.Object);
        AddAuthorization().SetAuthorized("Admin").SetRoles("Admin");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(40)]
    [InlineData(41)]
    public void InitialPage_RespectsPageSizeAndControlBoundary(int count)
    {
        var campaigns = CreateCampaigns(count);
        SetCampaigns(campaigns);
        var page = Render<TPage>();

        page.WaitForAssertion(() => Assert.Equal(
            ExpectedNames(count, 1), RenderedNames(page)));
        if (count <= 20)
        {
            Assert.Empty(page.FindAll(PaginationSelector));
            if (count == 0)
            {
                Assert.Single(page.FindAll(".empty-state"));
            }
        }
        else
        {
            AssertPage(page, count, 1);
        }
        VerifyLoadedOnce();
    }

    [Theory]
    [InlineData(21)]
    [InlineData(40)]
    [InlineData(41)]
    public void PreviousAndNext_NavigateOrderedPagesAndRespectBoundaries(int count)
    {
        SetCampaigns(CreateCampaigns(count));
        var page = Render<TPage>();
        page.WaitForAssertion(() => AssertPage(page, count, 1));

        int totalPages = (count + 19) / 20;
        for (int number = 2; number <= totalPages; number++)
        {
            Button(page, "Next").Click();
            AssertPage(page, count, number);
        }
        for (int number = totalPages - 1; number >= 1; number--)
        {
            Button(page, "Previous").Click();
            AssertPage(page, count, number);
        }

        VerifyLoadedOnce();
    }

    protected abstract void SetCampaigns(List<CampaignReadDto> campaigns);
    protected abstract void VerifyLoadedOnce();

    protected void AssertPage(IRenderedComponent<TPage> page, int count, int number)
    {
        int totalPages = (count + 19) / 20;
        int start = (number - 1) * 20 + 1;
        int end = Math.Min(number * 20, count);
        var navigation = page.Find(PaginationSelector);
        Assert.Contains("flex-wrap", navigation.ClassList);
        string text = Regex.Replace(navigation.TextContent, @"\s+", " ");
        Assert.Contains($"Page {number} of {totalPages}", text);
        Assert.Contains($"showing {start}-{end} of {count}", text);
        Assert.Equal(number == 1, Button(page, "Previous").HasAttribute("disabled"));
        Assert.Equal(number == totalPages, Button(page, "Next").HasAttribute("disabled"));
        Assert.Equal(ExpectedNames(count, number), RenderedNames(page));
    }

    protected AngleSharp.Dom.IElement Button(IRenderedComponent<TPage> page, string label) =>
        page.Find(PaginationSelector).QuerySelectorAll("button").Single(b => b.TextContent.Trim() == label);

    private string[] RenderedNames(IRenderedComponent<TPage> page) =>
        page.FindAll(CampaignNameSelector).Select(e => e.TextContent.Trim()).ToArray();

    private static string[] ExpectedNames(int count, int page) =>
        Enumerable.Range(1, count).Reverse().Skip((page - 1) * 20).Take(20)
            .Select(i => $"Campaign {i:D2}").ToArray();

    protected static List<CampaignReadDto> CreateCampaigns(int count) =>
        Enumerable.Range(1, count).Select(i => new CampaignReadDto
        {
            Id = Guid.NewGuid(),
            CampaignName = $"Campaign {i:D2}",
            StartDate = new DateTime(2024, 1, 1).AddDays(i),
            Status = Status.Opened
        }).ToList();
}

public class ClosedCampaignHistoryPaginationTests : CampaignPaginationTests<ClosedCampaignHistory>
{
    protected override string PaginationSelector => "nav[aria-label='Closed campaign pages']";
    protected override string CampaignNameSelector => "tbody .member-name-primary";

    protected override void SetCampaigns(List<CampaignReadDto> campaigns) =>
        CampaignService.Setup(s => s.GetAllClosedCampaignsAsync()).ReturnsAsync(campaigns);

    protected override void VerifyLoadedOnce() =>
        CampaignService.Verify(s => s.GetAllClosedCampaignsAsync(), Times.Once);
}

public class ReportPaginationTests : CampaignPaginationTests<Report>
{
    protected override string PaginationSelector => "nav[aria-label='Campaign report pages']";
    protected override string CampaignNameSelector => ".campaign-card .campaign-title span";

    protected override void SetCampaigns(List<CampaignReadDto> campaigns) =>
        CampaignService.Setup(s => s.GetAllOpenedCampaignsWithTotalsAsync())
            .ReturnsAsync(new CampaignListResponse { Campaigns = campaigns });

    protected override void VerifyLoadedOnce() =>
        CampaignService.Verify(s => s.GetAllOpenedCampaignsWithTotalsAsync(), Times.Once);

    [Fact]
    public void ClosingCampaign_ClampsCurrentPageWhenRefreshedListShrinks()
    {
        var initial = CreateCampaigns(41);
        var reduced = initial.Take(21).ToList();
        CampaignService.SetupSequence(s => s.GetAllOpenedCampaignsWithTotalsAsync())
            .ReturnsAsync(new CampaignListResponse { Campaigns = initial })
            .ReturnsAsync(new CampaignListResponse { Campaigns = reduced });
        CampaignService.Setup(s => s.CloseCampaignAsync(It.IsAny<CampaignToUpdateDto>()))
            .Returns(Task.CompletedTask);

        var page = Render<Report>();
        page.WaitForAssertion(() => AssertPage(page, 41, 1));
        Button(page, "Next").Click();
        Button(page, "Next").Click();
        AssertPage(page, 41, 3);

        page.Find("button[title='Close campaign']").Click();
        page.FindAll("button").Single(b => b.TextContent.Trim() == "Yes, Close Campaign").Click();

        page.WaitForAssertion(() => AssertPage(page, 21, 2));
        CampaignService.Verify(s => s.CloseCampaignAsync(It.Is<CampaignToUpdateDto>(dto => dto.Id == initial[0].Id)), Times.Once);
        CampaignService.Verify(s => s.GetAllOpenedCampaignsWithTotalsAsync(), Times.Exactly(2));
    }

    [Fact]
    public void ClosingCampaign_OnLastPageCanRefreshToEmpty()
    {
        var initial = CreateCampaigns(21);
        CampaignService.SetupSequence(s => s.GetAllOpenedCampaignsWithTotalsAsync())
            .ReturnsAsync(new CampaignListResponse { Campaigns = initial })
            .ReturnsAsync(new CampaignListResponse { Campaigns = [] });
        CampaignService.Setup(s => s.CloseCampaignAsync(It.IsAny<CampaignToUpdateDto>()))
            .Returns(Task.CompletedTask);

        var page = Render<Report>();
        page.WaitForAssertion(() => AssertPage(page, 21, 1));
        Button(page, "Next").Click();
        AssertPage(page, 21, 2);
        page.Find("button[title='Close campaign']").Click();
        page.FindAll("button").Single(b => b.TextContent.Trim() == "Yes, Close Campaign").Click();

        page.WaitForAssertion(() => Assert.Contains("No Campaigns Yet", page.Markup));
        Assert.Empty(page.FindAll(CampaignNameSelector));
        Assert.Empty(page.FindAll(PaginationSelector));
        CampaignService.Verify(s => s.CloseCampaignAsync(It.Is<CampaignToUpdateDto>(dto => dto.Id == initial[0].Id)), Times.Once);
        CampaignService.Verify(s => s.GetAllOpenedCampaignsWithTotalsAsync(), Times.Exactly(2));
    }
}