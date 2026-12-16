using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

/// <summary>Журнал відкривань дверцят контейнерів.</summary>
[ApiController]
[Route("api/devices/{deviceId:int}/door-events")]
[Authorize]
public class DoorEventsController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public DoorEventsController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Історія відкривань дверцят.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DoorEventDto>>> GetAll(
        int deviceId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to)
    {
        if (!await _db.Devices.AnyAsync(d => d.DeviceId == deviceId))
            return NotFound("Пристрій не знайдено.");

        if (from.HasValue && to.HasValue && from > to)
            return BadRequest("Некоректний часовий діапазон.");

        var query = _db.DoorEvents.AsNoTracking()
            .Where(e => e.DeviceId == deviceId);

        if (from.HasValue)
            query = query.Where(e => e.OpenedAt >= from.Value.UtcDateTime);

        if (to.HasValue)
            query = query.Where(e => e.OpenedAt <= to.Value.UtcDateTime);

        var events = await query
            .OrderBy(e => e.OpenedAt)
            .ThenBy(e => e.SeqNo)
            .ToListAsync();

        return Ok(events.Select(ToDto));
    }

    /// <summary>Реєстрація відкривання дверцят.</summary>
    [HttpPost]
    public async Task<ActionResult<DoorEventDto>> Create(
        int deviceId, DoorEventCreateDto dto)
    {
        var device = await _db.Devices.FindAsync(deviceId);

        if (device is null)
            return NotFound("Пристрій не знайдено.");

        if (!device.IsActive)
            return BadRequest("Пристрій деактивовано.");

        if (dto.OpenedAt == default)
            return BadRequest("Не вказано час відкривання.");

        if (dto.ClosedAt.HasValue && dto.ClosedAt < dto.OpenedAt)
            return BadRequest("Час закривання передує часу відкривання.");

        if (await _db.DoorEvents.AnyAsync(e =>
            e.DeviceId == deviceId && e.SeqNo == dto.SeqNo))
        {
            return Conflict("Подія з таким номером вже існує.");
        }

        var doorEvent = new DoorEvent
        {
            DeviceId = deviceId,
            SeqNo = dto.SeqNo,
            OpenedAt = dto.OpenedAt.UtcDateTime,
            ClosedAt = dto.ClosedAt?.UtcDateTime
        };

        device.LastSeenAt = DateTime.UtcNow;

        _db.DoorEvents.Add(doorEvent);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException pg &&
            pg.SqlState == PostgresErrorCodes.UniqueViolation &&
            pg.ConstraintName == "door_events_device_id_seq_no_key")
        {
            return Conflict("Подія з таким номером вже існує.");
        }

        return StatusCode(StatusCodes.Status201Created, ToDto(doorEvent));
    }

    /// <summary>Фіксація закривання дверцят.</summary>
    [HttpPatch("{seqNo:long}/close")]
    public async Task<ActionResult<DoorEventDto>> Close(
        int deviceId, long seqNo, DoorEventCloseDto dto)
    {
        var device = await _db.Devices.FindAsync(deviceId);

        if (device is null)
            return NotFound("Пристрій не знайдено.");

        if (!device.IsActive)
            return BadRequest("Пристрій деактивовано.");

        var doorEvent = await _db.DoorEvents
            .FirstOrDefaultAsync(e =>
                e.DeviceId == deviceId && e.SeqNo == seqNo);

        if (doorEvent is null)
            return NotFound("Подію не знайдено.");

        if (doorEvent.ClosedAt.HasValue)
            return Conflict("Час закривання вже зафіксовано.");

        if (dto.ClosedAt == default)
            return BadRequest("Не вказано час закривання.");

        var closedAt = dto.ClosedAt.UtcDateTime;

        if (closedAt < doorEvent.OpenedAt)
            return BadRequest("Час закривання передує часу відкривання.");

        // Оновлення лише незакритої події.
        var updated = await _db.DoorEvents
            .Where(e => e.DoorEventId == doorEvent.DoorEventId &&
                        e.ClosedAt == null)
            .ExecuteUpdateAsync(s =>
                s.SetProperty(e => e.ClosedAt, (DateTime?)closedAt));

        if (updated == 0)
            return Conflict("Подію вже закрито або видалено.");

        await _db.Entry(doorEvent).ReloadAsync();

        return Ok(ToDto(doorEvent));
    }

    private static DoorEventDto ToDto(DoorEvent e) => new(
        e.DoorEventId,
        e.DeviceId,
        e.SeqNo,
        e.OpenedAt,
        e.ClosedAt);
}
