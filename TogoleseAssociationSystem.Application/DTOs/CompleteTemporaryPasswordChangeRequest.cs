namespace TogoleseSolidarity.Application.DTOs;

public sealed class CompleteTemporaryPasswordChangeRequest
{
    public string Email { get; set; } = string.Empty;
    public string TemporaryPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
