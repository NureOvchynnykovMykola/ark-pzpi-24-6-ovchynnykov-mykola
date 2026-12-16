using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;
namespace VaccineStorage.Api.Controllers;

/// <summary>Історія калібрувань температурних зондів.</summary>
[ApiController]
[Authorize(Roles = "Admin,Operator")]
public class CalibrationsController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public CalibrationsController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Історія калібрувань одного зонда (від найновішого).</summary>
    [HttpGet("api/probes/{probeId:int}/calibrations")]
    public async Task<ActionResult<IEnumerable<CalibrationDto>>> GetForProbe(int probeId)
    {
        if (!await _db.Probes.AnyAsync(p => p.ProbeId == probeId))
            return NotFound($"Зонд з ідентифікатором {probeId} не існує.");

        var calibrations = await _db.Calibrations.AsNoTracking()
            .Where(c => c.ProbeId == probeId)
            .OrderByDescending(c => c.CalibratedAt)
            .ToListAsync();
        return Ok(calibrations.Select(ToDto));
    }

    /// <summary>Додавання запису про калібрування зонда.</summary>
    [HttpPost("api/probes/{probeId:int}/calibrations")]
    public async Task<ActionResult<CalibrationDto>> Create(int probeId, CalibrationCreateDto dto)
    {
        if (!await _db.Probes.AnyAsync(p => p.ProbeId == probeId))
            return NotFound($"Зонд з ідентифікатором {probeId} не існує.");

        var calibration = new Calibration
        {
            ProbeId = probeId,
            CalibratedAt = dto.CalibratedAt.UtcDateTime,
            OffsetC = dto.OffsetC,
            ReferenceDevice = dto.ReferenceDevice,
            CertificateNumber = dto.CertificateNumber,
            PerformedBy = dto.PerformedBy,
            NextDueAt = dto.NextDueAt
        };

        _db.Calibrations.Add(calibration);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetForProbe), new { probeId }, ToDto(calibration));
    }

    /// <summary>Видалення помилково внесеного запису про калібрування.</summary>
    [HttpDelete("api/calibrations/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var calibration = await _db.Calibrations.FindAsync(id);
        if (calibration is null)
            return NotFound();

        _db.Calibrations.Remove(calibration);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static CalibrationDto ToDto(Calibration c) => new(
        c.CalibrationId, c.ProbeId, c.CalibratedAt, c.OffsetC,
        c.ReferenceDevice, c.CertificateNumber, c.PerformedBy, c.NextDueAt);
}
