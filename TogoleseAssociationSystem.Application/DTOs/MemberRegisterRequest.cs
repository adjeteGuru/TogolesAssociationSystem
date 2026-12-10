namespace TogoleseSolidarity.Application.DTOs;

public class MemberRegisterRequest
{
    public required string Email { get; set; }
    public required string Password { get; set; }
    public string? PasswordConfirm { get; set; } = string.Empty;
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Telephone { get; set; }
}
