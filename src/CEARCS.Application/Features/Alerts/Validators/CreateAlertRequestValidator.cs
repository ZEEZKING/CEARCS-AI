using CEARCS.Application.Features.Alerts.DTOs;
using FluentValidation;

namespace CEARCS.Application.Features.Alerts.Validators;

public class CreateAlertRequestValidator : AbstractValidator<CreateAlertRequest>
{
    public CreateAlertRequestValidator()
    {
        RuleFor(x => x.AlertType)
            .IsInEnum().WithMessage("Invalid alert type.");

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180).WithMessage("Longitude must be between -180 and 180.");

        When(x => !string.IsNullOrEmpty(x.Description), () =>
        {
            RuleFor(x => x.Description!)
                .MaximumLength(2000).WithMessage("Description must not exceed 2000 characters.");
        });

        When(x => x.Analysis is not null, () =>
        {
            RuleFor(x => x.Analysis!.Classification)
                .NotEmpty().WithMessage("Classification is required when analysis is supplied.");
            RuleFor(x => x.Analysis!.Severity)
                .NotEmpty().WithMessage("Severity is required when analysis is supplied.");
            RuleFor(x => x.Analysis!.Confidence)
                .InclusiveBetween(0, 1.0).WithMessage("Confidence must be between 0 and 1.");
            RuleFor(x => x.Analysis!.Hazards)
                .NotNull().WithMessage("Hazards list must not be null.");
            RuleFor(x => x.Analysis!.FirstAidSteps)
                .NotNull().WithMessage("FirstAidSteps list must not be null.");
            RuleFor(x => x.Analysis!.RecommendedUnits)
                .NotNull().WithMessage("RecommendedUnits list must not be null.");
        });
    }
}
