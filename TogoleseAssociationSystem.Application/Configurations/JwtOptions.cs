namespace TogoleseSolidarity.Application.Configurations;

public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningkeySecret { get; set; } = string.Empty;
}
