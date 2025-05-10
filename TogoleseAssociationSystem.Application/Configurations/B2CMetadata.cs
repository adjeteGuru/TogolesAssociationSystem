using System.Text.Json.Serialization;

namespace TogoleseSolidarity.Application.Configurations;

public class B2CMetadata
{
    [JsonPropertyName("token_endpoint")]
    public string TokenEndpoint { get; set; } = string.Empty;

    [JsonPropertyName("issuer")]
    public string Issuer { get; set; } = string.Empty;
}
