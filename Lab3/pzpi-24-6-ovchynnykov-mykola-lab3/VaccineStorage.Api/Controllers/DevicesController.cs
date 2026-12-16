using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

/// <summary>IoT-пристрої та їхні температурні зонди.</summary>
[ApiController]
[Route("api/devices")]
[Authorize(Roles = "Admin,Operator")]
public class DevicesController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public DevicesController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Список пристроїв із зондами.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DeviceDto>>> GetAll()
    {
        var devices = await _db.Devices.AsNoTracking()
            .Include(d => d.Probes)
            .OrderBy(d => d.DeviceId)
            .ToListAsync();
        return Ok(devices.Select(ToDto));
    }

    /// <summary>Один пристрій за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceDto>> GetById(int id)
    {
        var device = await _db.Devices.AsNoTracking()
            .Include(d => d.Probes)
            .FirstOrDefaultAsync(d => d.DeviceId == id);
        if (device is null)
            return NotFound();
        return ToDto(device);
    }

    /// <summary>Реєстрація пристрою; одночасно створюються зонди для каналів 1 і 2.</summary>
    [HttpPost]
    public async Task<ActionResult<DeviceDto>> Create(DeviceCreateDto dto)
    {
        if (await _db.Devices.AnyAsync(d => d.SerialNumber == dto.SerialNumber))
            return Conflict($"Пристрій із серійним номером '{dto.SerialNumber}' вже зареєстровано.");

        var containerError = await CheckContainerAsync(dto.ContainerId, deviceId: null);
        if (containerError is not null)
            return containerError;

        var model = string.IsNullOrWhiteSpace(dto.ProbeModel) ? "DS18B20" : dto.ProbeModel;
        var device = new Device
        {
            SerialNumber = dto.SerialNumber,
            FirmwareVersion = dto.FirmwareVersion,
            ContainerId = dto.ContainerId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        device.Probes.Add(new Probe { Channel = 1, Model = model });
        device.Probes.Add(new Probe { Channel = 2, Model = model });

        _db.Devices.Add(device);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = device.DeviceId }, ToDto(device));
    }

    /// <summary>Оновлення пристрою (зокрема перенесення в інший контейнер).</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<DeviceDto>> Update(int id, DeviceUpdateDto dto)
    {
        var device = await _db.Devices.Include(d => d.Probes)
            .FirstOrDefaultAsync(d => d.DeviceId == id);
        if (device is null)
            return NotFound();

        var containerError = await CheckContainerAsync(dto.ContainerId, deviceId: id);
        if (containerError is not null)
            return containerError;

        device.ContainerId = dto.ContainerId;
        device.FirmwareVersion = dto.FirmwareVersion;
        device.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return ToDto(device);
    }

    /// <summary>Видалення пристрою (можливе лише, поки від нього немає вимірювань).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var device = await _db.Devices.FindAsync(id);
        if (device is null)
            return NotFound();

        _db.Devices.Remove(device);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict("Пристрій неможливо видалити: від нього вже надходили дані. Деактивуйте його замість видалення.");
        }
        return NoContent();
    }

    /// <summary>Перевіряє, що контейнер існує і в ньому ще немає іншого пристрою.</summary>
    private async Task<ActionResult?> CheckContainerAsync(int? containerId, int? deviceId)
    {
        if (containerId is null)
            return null;
        if (!await _db.Containers.AnyAsync(c => c.ContainerId == containerId))
            return BadRequest($"Контейнер з ідентифікатором {containerId} не існує.");
        if (await _db.Devices.AnyAsync(d => d.ContainerId == containerId && d.DeviceId != deviceId))
            return Conflict($"У контейнері {containerId} вже встановлено інший пристрій.");
        return null;
    }

    private static DeviceDto ToDto(Device d) => new(
        d.DeviceId, d.ContainerId, d.SerialNumber, d.FirmwareVersion,
        d.IsActive == true, d.LastSeenAt, d.CreatedAt,
        d.Probes.OrderBy(p => p.Channel).Select(p => new ProbeDto(p.ProbeId, p.Channel, p.Model)));
}
