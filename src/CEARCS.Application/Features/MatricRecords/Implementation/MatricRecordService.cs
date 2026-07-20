using CEARCS.Application.Features.Audit.Interfaces;
using CEARCS.Application.Features.MatricRecords.DTOs;
using CEARCS.Application.Features.MatricRecords.Interfaces;
using CEARCS.Application.Interfaces;
using CEARCS.Domain.Entities;

namespace CEARCS.Application.Features.MatricRecords.Implementation;

public class MatricRecordService : IMatricRecordService
{
    private readonly IRepository<MatricRecord> _matricRepository;
    private readonly IAuditService _auditService;

    public MatricRecordService(
        IRepository<MatricRecord> matricRepository,
        IAuditService auditService)
    {
        _matricRepository = matricRepository;
        _auditService = auditService;
    }

    public async Task<MatricUploadResult> UploadFromCsvAsync(
        Stream csvStream,
        Guid uploadedByAdminId,
        CancellationToken cancellationToken = default)
    {
        var toInsert = new List<MatricRecord>();
        var errors = new List<string>();
        int skipped = 0;
        int invalid = 0;
        int rowNumber = 0;

        using var reader = new StreamReader(csvStream);

        // Skip header row
        var header = await reader.ReadLineAsync(cancellationToken);
        if (header is null)
            return new MatricUploadResult(0, 0, 0, []);

        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
        {
            rowNumber++;

            if (string.IsNullOrWhiteSpace(line))
                continue;

            var columns = line.Split(',');

            // Expect: MatricNumber, FullName, Faculty, Department, Level
            if (columns.Length < 5)
            {
                errors.Add($"Row {rowNumber}: insufficient columns (expected 5, got {columns.Length}).");
                invalid++;
                continue;
            }

            var matricNumber = columns[0].Trim();
            var fullName = columns[1].Trim();
            var faculty = columns[2].Trim();
            var department = columns[3].Trim();
            var level = columns[4].Trim();

            if (string.IsNullOrEmpty(matricNumber) || string.IsNullOrEmpty(fullName))
            {
                errors.Add($"Row {rowNumber}: MatricNumber and FullName are required.");
                invalid++;
                continue;
            }

            // Duplicate check in DB
            bool existsInDb = await _matricRepository.ExistsAsync(
                m => m.MatricNumber == matricNumber, cancellationToken);

            if (existsInDb)
            {
                skipped++;
                continue;
            }

            // In-batch dedup
            if (toInsert.Any(r => r.MatricNumber == matricNumber))
            {
                skipped++;
                continue;
            }

            toInsert.Add(new MatricRecord
            {
                MatricNumber = matricNumber,
                FullName = fullName,
                Faculty = faculty,
                Department = department,
                Level = level,
                IsUsed = false
            });
        }

        foreach (var record in toInsert)
            await _matricRepository.AddAsync(record, cancellationToken);

        await _auditService.LogAsync(AuditActions.MatricUpload, "MatricRecord",
            userId: uploadedByAdminId, userType: "Admin",
            description: $"CSV upload: {toInsert.Count} inserted, {skipped} skipped, {invalid} invalid.",
            cancellationToken: cancellationToken);

        return new MatricUploadResult(toInsert.Count, skipped, invalid, errors);
    }

    public async Task<IReadOnlyList<MatricRecordResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var records = await _matricRepository.GetAllAsync(cancellationToken);
        return records.Select(MapToResponse).ToList();
    }

    public async Task<MatricRecordResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var record = await _matricRepository.GetAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Matric record {id} not found.");

        return MapToResponse(record);
    }

    private static MatricRecordResponse MapToResponse(MatricRecord m)
        => new(m.Id, m.MatricNumber, m.FullName, m.Faculty, m.Department, m.Level, m.IsUsed);
}
