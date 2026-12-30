using Microsoft.Extensions.Configuration;
using TogoleseSolidarity.Web.Configuration;

namespace TogoleseSolidarity.Web.Tests.Components;

internal static class TestCommunitySettings
{
    public static CommunitySettings Togo() => CommunitySettings.Load(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Community:Profile"] = "Togo",
            ["Community:Togo:ApiBaseAddress"] = "https://togo-api.example.test/"
        }).Build(), false);
}
