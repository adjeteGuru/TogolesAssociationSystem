using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TogoleseSolidarity.Web.Configuration;
using TogoleseSolidarity.Web.Layout;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class CommunityConfigurationTests : BunitContext
{
    private static Dictionary<string, string?> CustomValues() => new()
    {
        ["Community:Profile"] = "Custom",
        ["Community:Togo:ApiBaseAddress"] = "https://togo-api.example.test/",
        ["Community:Custom:Name"] = "Ghana Community",
        ["Community:Custom:LogoPath"] = "image/ghana.png",
        ["Community:Custom:ContactEmail"] = "contact@example.test",
        ["Community:Custom:AboutText"] = "About Ghana <script>alert('unsafe')</script>",
        ["Community:Custom:PrivacyText"] = "Our draft privacy information.",
        ["Community:Custom:ApiBaseAddress"] = "https://ghana-api.example.test"
    };

    private static CommunitySettings Load(Dictionary<string, string?> values) =>
        CommunitySettings.Load(new ConfigurationBuilder().AddInMemoryCollection(values).Build(), false);

    [Fact]
    public void CustomCommunity_UsesOnlyItsOwnBrandingAndContent()
    {
        var community = Load(CustomValues());
        Services.AddSingleton(community);

        var footer = Render<FooterMenu>();
        var about = Render<AboutUs>();
        var privacy = Render<Privacy>();
        Assert.Equal("https://ghana-api.example.test/", community.ApiBaseAddress.AbsoluteUri);
        Assert.Equal("image/ghana.png", footer.Find("img").GetAttribute("src"));
        Assert.Equal("Ghana Community", footer.Find("img").GetAttribute("alt"));
        Assert.Contains("contact@example.test", footer.Markup);
        Assert.DoesNotContain("togolesesolidarity", footer.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("About Ghana", about.Markup);
        Assert.DoesNotContain("Togolese", about.Markup);
        Assert.Empty(about.FindAll("script"));
        Assert.Contains("Our draft privacy information.", privacy.Markup);
        Assert.Contains("Draft for review", privacy.Markup);
        Assert.Contains("refreshToken", privacy.Find("section[aria-labelledby='browser-storage-heading']").TextContent);
        Assert.DoesNotContain("Togolese", privacy.Markup);
    }

    [Theory]
    [InlineData("Facebook (opens in a new tab)", "https://www.facebook.com/people/Togolese-Solidarity/61577023874206")]
    [InlineData("X, formerly Twitter (opens in a new tab)", "https://x.com/Togosolidarity")]
    [InlineData("Instagram (opens in a new tab)", "https://www.instagram.com/togolesesolidarity")]
    public void TogoSocialLinks_IdentifyTheirDestinationAndOpenSafely(string label, string url)
    {
        Services.AddSingleton(TestCommunitySettings.Togo());
        var link = Render<FooterMenu>().Find($"a[aria-label='{label}']");

        Assert.Equal(url, link.GetAttribute("href"));
        Assert.Equal("_blank", link.GetAttribute("target"));
        Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
    }

    [Theory]
    [InlineData("FacebookUrl", "Facebook (opens in a new tab)", "https://www.facebook.com/ghana-community")]
    [InlineData("XUrl", "X, formerly Twitter (opens in a new tab)", "https://x.com/ghana-community")]
    [InlineData("InstagramUrl", "Instagram (opens in a new tab)", "https://www.instagram.com/ghana-community")]
    public void CustomCommunity_UsesItsConfiguredSocialLinks(string key, string label, string url)
    {
        var values = CustomValues();
        values[$"Community:Custom:{key}"] = url;
        Services.AddSingleton(Load(values));

        var footer = Render<FooterMenu>();
        var link = footer.Find($"a[aria-label='{label}']");
        Assert.Equal(url, link.GetAttribute("href"));
        Assert.Equal("_blank", link.GetAttribute("target"));
        Assert.Equal("noopener noreferrer", link.GetAttribute("rel"));
        Assert.DoesNotContain("togolesesolidarity", footer.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CommunityWithoutSocialLinks_HidesFollowUs()
    {
        Services.AddSingleton(Load(CustomValues()));

        Assert.DoesNotContain("Follow Us", Render<FooterMenu>().Markup);
    }

    [Fact]
    public void TogoCommunity_CanOverrideOrHideSocialLinks()
    {
        var values = new Dictionary<string, string?>
        {
            ["Community:Profile"] = "Togo",
            ["Community:Togo:ApiBaseAddress"] = "https://togo-api.example.test/",
            ["Community:Togo:FacebookUrl"] = "https://www.facebook.com/new-profile",
            ["Community:Togo:XUrl"] = ""
        };
        Services.AddSingleton(Load(values));

        var footer = Render<FooterMenu>();
        Assert.Equal("https://www.facebook.com/new-profile", footer.Find("a[aria-label^='Facebook']").GetAttribute("href"));
        Assert.Empty(footer.FindAll("a[aria-label^='X,']"));
        Assert.Equal("https://www.instagram.com/togolesesolidarity", footer.Find("a[aria-label^='Instagram']").GetAttribute("href"));
    }

    [Fact]
    public void TogoCommunity_RejectsInvalidSocialLinks()
    {
        var values = new Dictionary<string, string?>
        {
            ["Community:Profile"] = "Togo",
            ["Community:Togo:ApiBaseAddress"] = "https://togo-api.example.test/",
            ["Community:Togo:InstagramUrl"] = "javascript:alert(1)"
        };

        Assert.Throws<InvalidOperationException>(() => Load(values));
    }

    [Fact]
    public void CustomCommunity_MustNotFallBackToTogoApi()
    {
        var values = CustomValues();
        values.Remove("Community:Custom:ApiBaseAddress");
        Assert.Throws<InvalidOperationException>(() => Load(values));
    }

    [Fact]
    public void CommunityProfile_MustMatchItsSettings()
    {
        var values = CustomValues();
        values["Community:Profile"] = "Togo";
        Assert.Throws<InvalidOperationException>(() => Load(values));
    }

    [Fact]
    public void CustomCommunity_RejectsTogoApiRegardlessOfTrailingSlash()
    {
        var values = CustomValues();
        values["Community:Togo:ApiBaseAddress"] = "https://togo-api.example.test/api";
        values["Community:Custom:ApiBaseAddress"] = "https://togo-api.example.test/api/";
        Assert.Throws<InvalidOperationException>(() => Load(values));
    }

    [Theory]
    [InlineData("Community:Custom:LogoPath", "../other.png")]
    [InlineData("Community:Custom:LogoPath", "https://other.example.test/logo.png")]
    [InlineData("Community:Custom:ApiBaseAddress", "http://ghana.example.test/")]
    [InlineData("Community:Custom:ApiBaseAddress", "https://togo-api.example.test/")]
    [InlineData("Community:Custom:FacebookUrl", "javascript:alert(1)")]
    [InlineData("Community:Custom:PrivacyText", "")]
    public void CustomCommunity_RejectsInvalidOrIncompleteSettings(string key, string value)
    {
        var values = CustomValues();
        values[key] = value;
        Assert.Throws<InvalidOperationException>(() => Load(values));
    }
}
