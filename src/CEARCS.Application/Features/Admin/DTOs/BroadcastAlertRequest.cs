using CEARCS.Domain.Enums;

namespace CEARCS.Application.Features.Admin.DTOs;

public record BroadcastAlertRequest(
    Guid AlertId,
    AlertType AlertType
);
