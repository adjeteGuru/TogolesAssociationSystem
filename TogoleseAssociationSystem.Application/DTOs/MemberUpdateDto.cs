using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Application.DTOs;

public class MemberUpdateDto
{
    public Guid Id { get; set; }

    [MaxLength(5)]
    public string? Title { get; set; }

    [Required]
    [MaxLength(50)]
    public string? FirstName { get; set; }

    [Required]
    [MaxLength(50)]
    public string? LastName { get; set; }

    [MaxLength(20)]
    public string? Telephone { get; set; }

    [MaxLength(100)]
    public string? Address { get; set; }

    [MaxLength(20)]
    public string? Postcode { get; set; }

    [MaxLength(50)]
    public string? City { get; set; }
    public bool IsActive { get; set; } = true;

    [MaxLength(100)]
    public string? NextOfKin { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? NextOfKinContact { get; set; }

    [MaxLength(20)]
    public string? Relationship { get; set; }
}
