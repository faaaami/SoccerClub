using backend.Application.DTOs.Auth;
using FluentValidation;

namespace backend.Application.Validators;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Reset token is required.")
            .MaximumLength(200);

        RuleFor(x => x.NewPassword).StrongPassword().OverridePropertyName("Password");
    }
}
