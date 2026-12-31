namespace TogoleseSolidarity.Application.DTOs;

/// <summary>Contact details an active member has opted to share for next-of-kin selection.</summary>
public sealed record NextOfKinContactResponse(Guid Id, string FullName, string Telephone);

/// <summary>Changes the signed-in member's own next-of-kin contact sharing preference.</summary>
public sealed record UpdateNextOfKinSharingRequest(bool? Enabled);
