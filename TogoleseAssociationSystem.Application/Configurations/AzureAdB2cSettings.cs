namespace TogoleseSolidarity.Application.Configurations;

public class AzureAdB2cSettings
{
    public string ClientId { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public string SignUpSignInPolicyId { get; set; } = string.Empty;
    public string ResetPasswordPolicyId { get; set; } = string.Empty;
    public string EditProfilePolicyId { get; set; } = string.Empty;
    public string SignInMetadataAddress { get; set; } = string.Empty;
    public string TenantId { get; set; } = string.Empty;
    public string IssuerSigninKey { get; set; } = string.Empty;
}
