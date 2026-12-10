namespace TogoleseSolidarity.Core.DTOs;

public sealed class AdminTemporaryPasswordResetResponse
{
    public string TemporaryPassword { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
