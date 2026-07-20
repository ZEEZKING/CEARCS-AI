using CEARCS.Application.Features.MatricRecords.DTOs;

namespace CEARCS.Application.Features.MatricRecords.Interfaces;

public interface IMatricRecordService
{
    /// <summary>
    /// Parses CSV content and bulk-inserts new matric records.
    /// Returns a summary of inserted, skipped, and invalid rows.
    /// </summary>
    Task<MatricUploadResult> UploadFromCsvAsync(Stream csvStream, Guid uploadedByAdminId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MatricRecordResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<MatricRecordResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

public record MatricUploadResult(
    int Inserted,
    int Skipped,
    int Invalid,
    IReadOnlyList<string> Errors
);
