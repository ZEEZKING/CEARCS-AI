using CEARCS.Application.Features.DeviceTokens.DTOs;
using FluentValidation;

namespace CEARCS.Application.Features.DeviceTokens.Validators;

public class RegisterDeviceTokenRequestValidator : AbstractValidator<RegisterDeviceTokenRequest>
{
    private static readonly string[] AllowedPlatforms = ["android", "ios", "web"];

    public RegisterDeviceTokenRequestValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Device token is required.")
            .MaximumLength(512).WithMessage("Device token is too long.");

        RuleFor(x => x.Platform)
            .NotEmpty().WithMessage("Platform is required.")
            .Must(p => AllowedPlatforms.Contains(p.ToLowerInvariant()))
            .WithMessage("Platform must be 'android', 'ios', or 'web'.");
    }
}
