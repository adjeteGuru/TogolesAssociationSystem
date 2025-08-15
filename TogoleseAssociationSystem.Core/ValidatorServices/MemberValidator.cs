using FluentValidation;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ValidatorServices;

public class MemberValidator : AbstractValidator<MemberToAdd>
{
    public MemberValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(20).WithMessage("Title cannot exceed 20 characters.");
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MaximumLength(50).WithMessage("First name cannot exceed 50 characters.");
        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MaximumLength(50).WithMessage("Last name cannot exceed 50 characters.");
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.")
            .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");
        RuleFor(x => x.Telephone)
            .NotEmpty().WithMessage("Telephone is required.")
            .Matches(@"^\+?[1-9]\d{1,14}$").WithMessage("Telephone must be a valid phone number.")
            .MaximumLength(15).WithMessage("Telephone cannot exceed 15 characters.");
        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Address is required.")
            .MaximumLength(200).WithMessage("Address cannot exceed 200 characters.");
        RuleFor(x => x.DateOfBirth)
            .NotEmpty().WithMessage("Date of birth is required.")
            .LessThanOrEqualTo(DateTime.Today).WithMessage("Date of birth cannot be in the future.")
            .When(x => x.DateOfBirth.HasValue, ApplyConditionTo.CurrentValidator);
        RuleFor(x => x.Postcode)
            .NotEmpty().WithMessage("Postcode is required.")
            .Matches(@"^\d{4,10}$").WithMessage("Postcode must be a valid format (4 to 10 digits).")
            .MaximumLength(10).WithMessage("Postcode cannot exceed 10 characters.");
        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City is required.")
            .MaximumLength(50).WithMessage("City cannot exceed 50 characters.");
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.")
            .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");
        RuleFor(x => x.NextOfKin)
            .NotEmpty().WithMessage("Next of kin is required.")
            .MaximumLength(100).WithMessage("Next of kin cannot exceed 100 characters.");
        RuleFor(x => x.NextOfKinContact)
            .NotEmpty().WithMessage("Next of kin contact is required.")
            .Matches(@"^\+?[1-9]\d{1,14}$").WithMessage("Next of kin contact must be a valid phone number.")
            .MaximumLength(15).WithMessage("Next of kin contact cannot exceed 15 characters.");

    }
}
