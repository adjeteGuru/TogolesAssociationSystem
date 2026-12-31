using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;

namespace TogoleseSolidarity.Web.Configuration;

public sealed record CommunitySettings(
    string Name,
    string LogoPath,
    string ContactEmail,
    string? ContactPhone,
    string? FacebookUrl,
    string? XUrl,
    string? InstagramUrl,
    string? AboutText,
    string? PrivacyText,
    bool UseTogoContent,
    Uri ApiBaseAddress)
{
    public static CommunitySettings Load(IConfiguration configuration, bool isDevelopment)
    {
        string profile = Required(configuration, "Community:Profile");
        if (profile.Equals("Togo", StringComparison.OrdinalIgnoreCase))
        {
            if (configuration.GetSection("Community:Custom").GetChildren().Any())
                throw new InvalidOperationException("Set Community:Profile to Custom when configuring a different community.");

            return new CommunitySettings(
                "Togo Diaspora Solidarité",
                "image/Logo2.png",
                "togolesesolidarity@gmail.com",
                "+447508330644",
                OptionalHttpsUrl(configuration, "Community:Togo:FacebookUrl", "https://www.facebook.com/people/Togolese-Solidarity/61577023874206"),
                OptionalHttpsUrl(configuration, "Community:Togo:XUrl", "https://x.com/Togosolidarity"),
                OptionalHttpsUrl(configuration, "Community:Togo:InstagramUrl", "https://www.instagram.com/togolesesolidarity"),
                null,
                null,
                true,
                ApiAddress(Required(configuration, "Community:Togo:ApiBaseAddress"), isDevelopment));
        }

        if (!profile.Equals("Custom", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Community:Profile must be Togo or Custom.");

        const string prefix = "Community:Custom:";
        string email = Required(configuration, prefix + "ContactEmail");
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new InvalidOperationException("Community:Custom:ContactEmail must be a valid email address.");

        string logo = Required(configuration, prefix + "LogoPath");
        if (!Regex.IsMatch(logo, @"^[A-Za-z0-9][A-Za-z0-9/_.-]*$") ||
            logo.Split('/').Any(part => part is "." or ".." or ""))
            throw new InvalidOperationException("Community:Custom:LogoPath must be a relative path within the website.");

        Uri apiAddress = ApiAddress(Required(configuration, prefix + "ApiBaseAddress"), isDevelopment);
        string? togoApi = Optional(configuration, "Community:Togo:ApiBaseAddress");
        if (togoApi is not null &&
            Uri.Compare(apiAddress, ApiAddress(togoApi, isDevelopment), UriComponents.SchemeAndServer | UriComponents.Path,
                UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0)
            throw new InvalidOperationException("A custom community must use its own API address.");

        return new CommunitySettings(
            Required(configuration, prefix + "Name"),
            logo,
            email,
            Optional(configuration, prefix + "ContactPhone"),
            OptionalHttpsUrl(configuration, prefix + "FacebookUrl"),
            OptionalHttpsUrl(configuration, prefix + "XUrl"),
            OptionalHttpsUrl(configuration, prefix + "InstagramUrl"),
            Required(configuration, prefix + "AboutText"),
            Required(configuration, prefix + "PrivacyText"),
            false,
            apiAddress);
    }

    private static string Required(IConfiguration configuration, string key) =>
        Optional(configuration, key) ?? throw new InvalidOperationException($"{key} must be configured.");

    private static string? Optional(IConfiguration configuration, string key)
    {
        string? value = configuration[key]?.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static string? OptionalHttpsUrl(IConfiguration configuration, string key, string? defaultValue = null)
    {
        string? configuredValue = configuration[key];
        if (configuredValue is null) return defaultValue;
        string value = configuredValue.Trim();
        if (value.Length == 0) return null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo))
            throw new InvalidOperationException($"{key} must be an HTTPS URL without credentials.");
        return uri.AbsoluteUri;
    }

    private static Uri ApiAddress(string value, bool isDevelopment)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps &&
             !(isDevelopment && uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("The community API address must be an HTTPS URL without credentials, query or fragment.");

        return uri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal) ? uri : new Uri(uri.AbsoluteUri + "/");
    }
}
