using FluentValidation;
using backend.Application.DTOs.Auth;

namespace backend.Application.Validators;

public class LoginRequestValidator:AbstractValidator<LoginRequest>
{
    public  LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotNull().NotEmpty();
        RuleFor(x => x.Password).NotNull().NotEmpty();
    }
}