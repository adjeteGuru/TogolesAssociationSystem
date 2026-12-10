using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.DTOs;

public class MemberRegisterRequestModel
{
    [Required(ErrorMessage = "Email is required")]
    public required string Email { get; set; }

    [Required(ErrorMessage = "Password is required")]
    public string? Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm password is required")]
    public string? PasswordConfirm { get; set; } = string.Empty;

    [Required(ErrorMessage = "First name is required")]
    public required string FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required")]
    public required string LastName { get; set; }

    [Required(ErrorMessage = "Telephone is required")]
    public required string Telephone { get; set; }
}
