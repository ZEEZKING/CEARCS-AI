using CEARCS.Application.Features.Admin.DTOs;
using FluentValidation;

namespace CEARCS.Application.Features.Admin.Validators;

public class BroadcastAlertRequestValidator : AbstractValidator<BroadcastAlertRequest>
{
    public BroadcastAlertRequestValidator()
    {
        RuleFor(x => x.AlertId)
            .NotEmpty().WithMessage("Alert ID is required.");

        RuleFor(x => x.AlertType)
            .IsInEnum().WithMessage("Invalid alert type.");
    }
}
