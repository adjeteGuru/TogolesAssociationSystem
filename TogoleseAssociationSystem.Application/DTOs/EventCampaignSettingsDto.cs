using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Application.DTOs;

/// <summary>Controls whether administrators can create association event campaigns.</summary>
public sealed record EventCampaignSettingsDto(bool Enabled);

/// <summary>Specifies the event campaign feature setting.</summary>
public sealed record UpdateEventCampaignSettingsRequest
{
    [Required]
    public bool? Enabled { get; init; }
}
