using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

/// <summary>Контейнери (холодильники, морозильники, транспортні бокси).</summary>
[ApiController]
[Route("api/containers")]
[Authorize(Roles = "Admin,Operator")]
public class ContainersController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public ContainersController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Список контейнерів, за потреби — лише одного закладу.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ContainerDto>>> GetAll([FromQuery] int? facilityId)
    {
        var query = _db.Containers.AsNoTracking().AsQueryable();
        if (facilityId.HasValue)
            query = query.Where(c => c.FacilityId == facilityId.Value);

        var containers = await query.OrderBy(c => c.ContainerId).ToListAsync();
        return Ok(containers.Select(ToDto));
    }

    /// <summary>Один контейнер за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContainerDto>> GetById(int id)
    {
        var container = await _db.Containers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ContainerId == id);
        if (container is null)
            return NotFound();
        return ToDto(container);
    }

    /// <summary>Пошук контейнера за QR-кодом (для мобільного застосунку).</summary>
    [HttpGet("by-qr/{qrCode}")]
    public async Task<ActionResult<ContainerDto>> GetByQr(string qrCode)
    {
        var container = await _db.Containers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.QrCode == qrCode);
        if (container is null)
            return NotFound();
        return ToDto(container);
    }

    /// <summary>Створення контейнера.</summary>
    [HttpPost]
    public async Task<ActionResult<ContainerDto>> Create(ContainerSaveDto dto)
    {
        if (!await _db.Facilities.AnyAsync(f => f.FacilityId == dto.FacilityId))
            return BadRequest($"Заклад з ідентифікатором {dto.FacilityId} не існує.");
        if (await _db.Containers.AnyAsync(c => c.QrCode == dto.QrCode))
            return Conflict($"Контейнер з QR-кодом '{dto.QrCode}' вже існує.");

        var container = new Container
        {
            FacilityId = dto.FacilityId,
            Name = dto.Name,
            QrCode = dto.QrCode,
            Type = dto.Type,
            Description = dto.Description,
            CreatedAt = DateTime.UtcNow
        };

        _db.Containers.Add(container);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = container.ContainerId }, ToDto(container));
    }

    /// <summary>Оновлення контейнера.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ContainerDto>> Update(int id, ContainerSaveDto dto)
    {
        var container = await _db.Containers.FindAsync(id);
        if (container is null)
            return NotFound();

        if (!await _db.Facilities.AnyAsync(f => f.FacilityId == dto.FacilityId))
            return BadRequest($"Заклад з ідентифікатором {dto.FacilityId} не існує.");
        if (await _db.Containers.AnyAsync(c => c.QrCode == dto.QrCode && c.ContainerId != id))
            return Conflict($"Контейнер з QR-кодом '{dto.QrCode}' вже існує.");

        container.FacilityId = dto.FacilityId;
        container.Name = dto.Name;
        container.QrCode = dto.QrCode;
        container.Type = dto.Type;
        container.Description = dto.Description;

        await _db.SaveChangesAsync();
        return ToDto(container);
    }

    /// <summary>Видалення контейнера (можливе лише без пов'язаних записів).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var container = await _db.Containers.FindAsync(id);
        if (container is null)
            return NotFound();

        _db.Containers.Remove(container);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict("Контейнер неможливо видалити: для нього вже є розміщення партій, приймання або інциденти.");
        }
        return NoContent();
    }

    private static ContainerDto ToDto(Container c) =>
        new(c.ContainerId, c.FacilityId, c.Name, c.QrCode, c.Type, c.Description, c.CreatedAt);
}
