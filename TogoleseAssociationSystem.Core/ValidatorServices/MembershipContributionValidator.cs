using FluentValidation;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.Core.ValidatorServices;

public class MembershipContributionValidator : AbstractValidator<MembershipContributionToAdd>
{
    public MembershipContributionValidator()
    {
        RuleFor(x => x.ContributionName)
            .NotEmpty().WithMessage("Contribution name is required.")
            .MaximumLength(100).WithMessage("Contribution name cannot exceed 100 characters.");
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero.");
        RuleFor(x => x.DateOfContribution)
            .LessThanOrEqualTo(DateTime.Today).WithMessage("Date of contribution cannot be in the future.")
            .When(x => x.DateOfContribution.HasValue, ApplyConditionTo.CurrentValidator);
        RuleFor(x => x.MemberFirstName)
            .NotEmpty().WithMessage("Member first name is required.")
            .MaximumLength(50).WithMessage("Member first name cannot exceed 50 characters.");
        RuleFor(x => x.MemberLastName)
            .NotEmpty().WithMessage("Member last name is required.")
            .MaximumLength(50).WithMessage("Member last name cannot exceed 50 characters.");

    }
}
