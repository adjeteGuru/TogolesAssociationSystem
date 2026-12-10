using FluentValidation;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Validations;

public class MemberRegisterRequestValidator : AbstractValidator<MemberRegisterRequestModel>
{
    // Common dummy/temporary email domains and patterns
    private static readonly HashSet<string> DummyEmailDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "example.com",
        "example.org",
        "test.com",
        "test.org",
        "sample.com",
        "dummy.com",
        "temp.com",
        "tempmail.com",
        "throwaway.email",
        "mailinator.com",
        "guerrillamail.com",
        "10minutemail.com",
        "trashmail.com",
        "fakeinbox.com",
        "maildrop.cc",
        "yopmail.com"
    };

    public MemberRegisterRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MinimumLength(2).WithMessage("First name must be at least 2 characters.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MinimumLength(2).WithMessage("Last name must be at least 2 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a number.")
            .Matches("[\\W_]").WithMessage("Password must contain a special character.");

        RuleFor(x => x.PasswordConfirm)
            .NotEmpty().WithMessage("Please confirm your password.")
            .Equal(x => x.Password).WithMessage("Passwords do not match.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .Must(BeAValidEmailDomain).WithMessage("Please use a valid email address. Temporary or dummy email addresses are not allowed.")
            .Must(NotContainDummyPatterns).WithMessage("Please use a real email address. Test or dummy emails are not accepted.");
    }

    private bool BeAValidEmailDomain(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true; // Let NotEmpty handle this

        try
        {
            var domain = email.Split('@').LastOrDefault()?.ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(domain))
                return false;

            // Check against known dummy domains
            return !DummyEmailDomains.Contains(domain);
        }
        catch
        {
            return false;
        }
    }

    private bool NotContainDummyPatterns(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true; // Let NotEmpty handle this

        var lowerEmail = email.ToLowerInvariant();

        // Check for common dummy patterns in the email address
        var dummyPatterns = new[]
        {
            "test@",
            "dummy@",
            "fake@",
            "temp@",
            "example@",
            "noreply@",
            "donotreply@"
        };

        return !dummyPatterns.Any(pattern => lowerEmail.StartsWith(pattern));
    }
}
