using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

/// <summary>Медичні заклади.</summary>
[ApiController]
[Route("api/facilities")]
[Authorize(Roles = "Admin,Operator")]
public class FacilitiesController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public FacilitiesController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Список закладів.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<FacilityDto>>> GetAll()
    {
        var facilities = await _db.Facilities.AsNoTracking()
            .OrderBy(f => f.FacilityId)
            .ToListAsync();
        return Ok(facilities.Select(ToDto));
    }

    /// <summary>Один заклад за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<FacilityDto>> GetById(int id)
    {
        var facility = await _db.Facilities.AsNoTracking()
            .FirstOrDefaultAsync(f => f.FacilityId == id);
        if (facility is null)
            return NotFound();
        return ToDto(facility);
    }

    /// <summary>Створення закладу.</summary>
    [HttpPost]
    public async Task<ActionResult<FacilityDto>> Create(FacilitySaveDto dto)
    {
        var facility = new Facility
        {
            Name = dto.Name,
            Address = dto.Address,
            TimeZone = dto.TimeZone,
            CreatedAt = DateTime.UtcNow
        };

        _db.Facilities.Add(facility);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = facility.FacilityId }, ToDto(facility));
    }

    /// <summary>Оновлення закладу.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<FacilityDto>> Update(int id, FacilitySaveDto dto)
    {
        var facility = await _db.Facilities.FindAsync(id);
        if (facility is null)
            return NotFound();

        facility.Name = dto.Name;
        facility.Address = dto.Address;
        facility.TimeZone = dto.TimeZone;

        await _db.SaveChangesAsync();
        return ToDto(facility);
    }

    /// <summary>Видалення закладу (можливе лише без контейнерів).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var facility = await _db.Facilities.FindAsync(id);
        if (facility is null)
            return NotFound();

        _db.Facilities.Remove(facility);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict("Заклад неможливо видалити: до нього прив'язані контейнери.");
        }
        return NoContent();
    }

    private static FacilityDto ToDto(Facility f) =>
        new(f.FacilityId, f.Name, f.Address, f.TimeZone, f.CreatedAt);
}
