namespace TogoleseSolidarity.Application.DTOs;

public class RegistrationResponse
{
    public string? RegistrationToken { get; set; }
    public DateTime ExpiresAt { get; set; }
}
