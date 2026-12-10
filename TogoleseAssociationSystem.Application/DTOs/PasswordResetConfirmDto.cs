namespace TogoleseSolidarity.Application.DTOs;

public class PasswordResetConfirmDto 
{ 
    public string Token { get; set; } = string.Empty; 
    public string NewPassword { get; set; } = string.Empty;
}