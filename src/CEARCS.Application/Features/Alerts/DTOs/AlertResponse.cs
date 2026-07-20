using System;
using CEARCS.Domain.Enums;

namespace CEARCS.Application.Features.Alerts.DTOs;

public record AlertResponse(
    Guid Id,
    Guid StudentId,
    string StudentFullName,
    AlertType AlertType,
    double Latitude,
    double Longitude,
    AlertStatus AlertStatus,
    double ConfidenceScore,
    int ReporterCount,
    DateTime AdminResponseDeadline,
    DateTime LastReportedAt,
    DateTime CreatedAt,
    AlertAnalysisDto? AIAnalysis = null
);
