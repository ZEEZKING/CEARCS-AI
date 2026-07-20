using CEARCS.Application.Features.Auth.DTOs;
using FluentValidation;

namespace CEARCS.Application.Features.Auth.Validators;

public class RegisterStudentRequestValidator : AbstractValidator<RegisterStudentRequest>
{
    public RegisterStudentRequestValidator()
    {
        RuleFor(x => x.MatricNumber)
            .NotEmpty().WithMessage("Matric number is required.")
            .MaximumLength(20);

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(150);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email address.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(20);

        RuleFor(x => x.TelegramChatId)
            .GreaterThan(0)
            .When(x => x.TelegramChatId.HasValue)
            .WithMessage("Telegram ChatId must be greater than 0.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.");
    }
}
