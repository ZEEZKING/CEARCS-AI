namespace CEARCS.Application.Features.MatricRecords.DTOs;

public record MatricRecordResponse(
    Guid Id,
    string MatricNumber,
    string FullName,
    string Faculty,
    string Department,
    string Level,
    bool IsUsed
);
