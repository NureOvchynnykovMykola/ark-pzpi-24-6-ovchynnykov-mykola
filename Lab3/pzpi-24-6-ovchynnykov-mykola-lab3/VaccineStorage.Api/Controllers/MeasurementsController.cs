using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;
using VaccineStorage.Api.Services;

namespace VaccineStorage.Api.Controllers;

/// <summary>Температурні вимірювання IoT-пристроїв.</summary>
[ApiController]
[Route("api/devices/{deviceId:int}/measurements")]
[Authorize]
public class MeasurementsController : ControllerBase
{
    private readonly VaccineDbContext _db;
    private readonly TemperatureAnalysisService _temperatureAnalysis;

    public MeasurementsController(
        VaccineDbContext db,
        TemperatureAnalysisService temperatureAnalysis)
    {
        _db = db;
        _temperatureAnalysis = temperatureAnalysis;
    }

    /// <summary>Історія вимірювань пристрою.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MeasurementDto>>> GetAll(
        int deviceId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to)
    {
        if (!await _db.Devices.AnyAsync(d => d.DeviceId == deviceId))
            return NotFound("Пристрій не знайдено.");

        if (from.HasValue && to.HasValue && from > to)
            return BadRequest("Некоректний часовий діапазон.");

        var query = _db.Measurements.AsNoTracking()
            .Where(m => m.DeviceId == deviceId);

        if (from.HasValue)
            query = query.Where(m => m.RecordedAt >= from.Value.UtcDateTime);

        if (to.HasValue)
            query = query.Where(m => m.RecordedAt <= to.Value.UtcDateTime);

        var measurements = await query
            .OrderBy(m => m.RecordedAt)
            .ThenBy(m => m.SeqNo)
            .ToListAsync();

        return Ok(measurements.Select(ToDto));
    }

    /// <summary>Останнє вимірювання пристрою.</summary>
    [HttpGet("latest")]
    public async Task<ActionResult<MeasurementDto>> GetLatest(int deviceId)
    {
        var measurement = await _db.Measurements.AsNoTracking()
            .Where(m => m.DeviceId == deviceId)
            .OrderByDescending(m => m.RecordedAt)
            .ThenByDescending(m => m.SeqNo)
            .FirstOrDefaultAsync();

        if (measurement is null)
            return NotFound("Вимірювання не знайдено.");

        return ToDto(measurement);
    }

    /// <summary>Реєстрація нового вимірювання.</summary>
    [HttpPost]
    public async Task<ActionResult<MeasurementDto>> Create(
        int deviceId, MeasurementCreateDto dto)
    {
        var device = await _db.Devices.FindAsync(deviceId);

        if (device is null)
            return NotFound("Пристрій не знайдено.");

        if (device.IsActive != true)
            return BadRequest("Пристрій деактивовано.");

        if (dto.RecordedAt == default)
            return BadRequest("Не вказано час вимірювання.");

        if (await _db.Measurements.AnyAsync(m =>
            m.DeviceId == deviceId && m.SeqNo == dto.SeqNo))
        {
            return Conflict("Вимірювання з таким номером вже існує.");
        }

        var now = DateTime.UtcNow;

        var measurement = new Measurement
        {
            DeviceId = deviceId,
            SeqNo = dto.SeqNo,
            RecordedAt = dto.RecordedAt.UtcDateTime,
            ReceivedAt = now,
            Probe1C = dto.Probe1C,
            Probe2C = dto.Probe2C,
            DoorOpen = dto.DoorOpen
        };

        device.LastSeenAt = now;

        _db.Measurements.Add(measurement);

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        try
        {
            await _db.SaveChangesAsync();

            await _temperatureAnalysis.AnalyzeAsync(measurement);

            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException pg &&
            pg.SqlState == PostgresErrorCodes.UniqueViolation &&
            pg.ConstraintName == "measurements_device_id_seq_no_key")
        {
            return Conflict("Вимірювання з таким номером вже існує.");
        }

        return StatusCode(StatusCodes.Status201Created, ToDto(measurement));
    }

    /// <summary>Виявлення пропусків у журналі вимірювань.</summary>
    [HttpGet("gaps")]
    public async Task<IActionResult> GetGaps(int deviceId)
    {
        if (!await _db.Devices.AnyAsync(
            d => d.DeviceId == deviceId))
            return NotFound("Пристрій не знайдено.");

        var measurements = await _db.Measurements
            .AsNoTracking()
            .Where(m => m.DeviceId == deviceId)
            .OrderBy(m => m.RecordedAt)
            .ThenBy(m => m.SeqNo)
            .ToListAsync();

        var gaps = new List<object>();

        for (int i = 1; i < measurements.Count; i++)
        {
            var previous = measurements[i - 1];
            var current = measurements[i];

            var minutes = Math.Round(
                (current.RecordedAt - previous.RecordedAt)
                .TotalMinutes, 2);

            if (minutes > 2)
            {
                gaps.Add(new
                {
                    from = previous.RecordedAt,
                    to = current.RecordedAt,
                    durationMinutes = minutes
                });
            }
        }

        return Ok(gaps);
    }

    private static MeasurementDto ToDto(Measurement m) => new(
        m.MeasurementId,
        m.DeviceId,
        m.SeqNo,
        m.RecordedAt,
        m.ReceivedAt,
        m.Probe1C,
        m.Probe2C,
        m.DoorOpen);
}
