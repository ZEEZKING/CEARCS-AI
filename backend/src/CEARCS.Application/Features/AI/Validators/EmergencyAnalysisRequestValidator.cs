using CEARCS.Application.Features.AI.DTOs;
using FluentValidation;

namespace CEARCS.Application.Features.AI.Validators;

public class EmergencyAnalysisRequestValidator : AbstractValidator<EmergencyAnalysisRequest>
{
    public EmergencyAnalysisRequestValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required and cannot be empty.")
            .MaximumLength(2000).WithMessage("Description must not exceed 2000 characters.");

        When(x => x.Latitude.HasValue, () =>
        {
            RuleFor(x => x.Latitude!.Value)
                .InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");
        });

        When(x => x.Longitude.HasValue, () =>
        {
            RuleFor(x => x.Longitude!.Value)
                .InclusiveBetween(-180, 180).WithMessage("Longitude must be between -180 and 180.");
        });
    }
}
