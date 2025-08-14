using FluentValidation;
using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.Core.ValidatorServices;

public class MembershipContributionValidator : AbstractValidator<MembershipContribution>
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

    }
}
