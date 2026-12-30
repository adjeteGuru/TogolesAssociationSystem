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
        Assert.DoesNotContain("Togolese", privacy.Markup);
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
