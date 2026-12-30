using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TogoleseSolidarity.Web.Layout;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class PrivacyInformationTests : BunitContext
{
    public PrivacyInformationTests() => Services.AddSingleton(TestCommunitySettings.Togo());

    [Fact]
    public void PrivacyPage_ExplainsDraftStatusAndCurrentDeathHandling()
    {
        var page = Render<Privacy>();

        Assert.Contains("not yet a complete privacy notice", page.Markup);
        Assert.Contains("does not currently", page.Markup);
        Assert.Contains("automatically delete", page.Markup);
    }

    [Fact]
    public void Footer_LinksToPrivacyPage()
    {
        var footer = Render<FooterMenu>();

        Assert.Contains(footer.FindAll("a"), link => link.GetAttribute("href") == "privacy");
    }
}
