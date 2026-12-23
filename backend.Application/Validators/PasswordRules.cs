using FluentValidation;

namespace backend.Application.Validators;

// One set of password rules for registering, resetting and changing a password.
public static class PasswordRules
{
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(72) // BCrypt only uses the first 72 bytes
            .Matches("[A-Za-z]").WithMessage("Password must contain a letter.")
            .Matches("[0-9]").WithMessage("Password must contain a number.");
}
