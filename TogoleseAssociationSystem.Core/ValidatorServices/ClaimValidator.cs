using FluentValidation;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ValidatorServices;

public class ClaimValidator : AbstractValidator<ClaimToAdd>
{
    public ClaimValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters.");
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
        RuleFor(x => x.NextOfKinName)
            .NotEmpty().WithMessage("Next of kin name is required.")
            .MaximumLength(100).WithMessage("Next of kin name cannot exceed 100 characters.");
        RuleFor(x => x.NextOfKinContact)
            .NotEmpty().WithMessage("Next of kin contact is required.")
            .Matches(@"^\+?[1-9]\d{1,14}$").WithMessage("Next of kin contact must be a valid phone number.");
        RuleFor(x => x.ClaimType)
            .IsInEnum().WithMessage("Claim type is invalid. Please select a valid claim type.");
        RuleFor(x => x.ClaimDate)
            .LessThanOrEqualTo(DateTime.Today).WithMessage("Claim date cannot be in the future.")
            .When(x => x.ClaimDate.HasValue, ApplyConditionTo.CurrentValidator);

    }
}
