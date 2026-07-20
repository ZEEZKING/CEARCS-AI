using CEARCS.Application.Features.MatricRecords.DTOs;
using CEARCS.Application.Features.MatricRecords.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CEARCS.Web.Controllers;

[ApiController]
[Route("api/matric-records")]
[Authorize(Roles = "Admin")]
public class MatricRecordsController : ControllerBase
{
    private readonly IMatricRecordService _matricService;

    public MatricRecordsController(IMatricRecordService matricService)
    {
        _matricService = matricService;
    }

    /// <summary>
    /// Upload a CSV file of matric records. Expected columns (with header row):
    /// MatricNumber, FullName, Faculty, Department, Level
    /// </summary>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(MatricUploadResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "CSV file is required." });

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Only CSV files are accepted." });

        var adminId = GetAdminId();
        if (adminId == Guid.Empty)
            return Unauthorized(new { message = "Invalid token." });

        await using var stream = file.OpenReadStream();
        var result = await _matricService.UploadFromCsvAsync(stream, adminId, cancellationToken);

        return Ok(result);
    }

    /// <summary>Get all matric records.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MatricRecordResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var records = await _matricService.GetAllAsync(cancellationToken);
        return Ok(records);
    }

    /// <summary>Get a single matric record by ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MatricRecordResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var record = await _matricService.GetByIdAsync(id, cancellationToken);
            return Ok(record);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    private Guid GetAdminId()
    {
        var sub = User.FindFirstValue("sub")
               ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
