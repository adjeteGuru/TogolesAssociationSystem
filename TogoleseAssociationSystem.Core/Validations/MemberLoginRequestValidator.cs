using FluentValidation;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Validations;

public class MemberLoginRequestValidator : AbstractValidator<MemberLoginRequest>
{
    public MemberLoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Please enter a valid email address.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}
