using CEARCS.Application.Features.Auth.DTOs;
using FluentValidation;

namespace CEARCS.Application.Features.Auth.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.MatricNumber)
            .NotEmpty().WithMessage("Matric number is required.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}
