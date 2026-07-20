using System;
using System.Collections.Generic;
using CEARCS.Domain.Enums;

namespace CEARCS.Application.Features.Alerts.DTOs;

public record AlertReporterDto(
    Guid StudentId,
    string StudentFullName,
    DateTime ReportedAt
);

public record AlertDetailsResponse(
    Guid Id,
    Guid StudentId,
    string StudentFullName,
    AlertType AlertType,
    double Latitude,
    double Longitude,
    AlertStatus AlertStatus,
    double ConfidenceScore,
    DateTime AdminResponseDeadline,
    DateTime LastReportedAt,
    DateTime CreatedAt,
    IReadOnlyList<AlertReporterDto> Reporters,
    AlertAnalysisDto? AIAnalysis = null
);
