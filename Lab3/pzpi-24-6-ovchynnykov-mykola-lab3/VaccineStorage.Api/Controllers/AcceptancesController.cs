using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace VaccineStorage.Api.Controllers;

/// <summary>Облік приймання партій вакцин.</summary>
[ApiController]
[Route("api/acceptances")]
[Authorize(Roles = "Admin,Operator")]
public class AcceptancesController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public AcceptancesController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Отримання історії приймань.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AcceptanceDto>>> GetAll(
        [FromQuery] int? batchId,
        [FromQuery] int? containerId,
        [FromQuery] int? userId)
    {
        var query = _db.Acceptances.AsNoTracking().AsQueryable();

        if (batchId.HasValue)
            query = query.Where(a => a.BatchId == batchId.Value);

        if (containerId.HasValue)
            query = query.Where(a => a.ContainerId == containerId.Value);

        if (userId.HasValue)
            query = query.Where(a => a.UserId == userId.Value);

        var acceptances = await query
            .OrderByDescending(a => a.AcceptedAt)
            .ToListAsync();

        return Ok(acceptances.Select(ToDto));
    }

    /// <summary>Отримання приймання за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AcceptanceDto>> GetById(int id)
    {
        var acceptance = await _db.Acceptances.AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcceptanceId == id);

        if (acceptance is null)
            return NotFound("Запис приймання не знайдено.");

        return ToDto(acceptance);
    }

    /// <summary>Реєстрація приймання партії вакцин.</summary>
    [HttpPost]
    public async Task<ActionResult<AcceptanceDto>> Create(
        AcceptanceCreateDto dto)
    {
        if (!await _db.VaccineBatches.AnyAsync(
            b => b.BatchId == dto.BatchId))
            return BadRequest("Партію вакцин не знайдено.");

        var container = await _db.Containers.FindAsync(dto.ContainerId);

        if (container is null)
            return BadRequest("Контейнер не знайдено.");

        var user = await _db.Users.FindAsync(dto.UserId);

        if (user is null)
            return BadRequest("Користувача не знайдено.");

        if (user.IsBlocked)
            return BadRequest("Користувача заблоковано.");

        if (user.FacilityId != container.FacilityId)
            return BadRequest("Працівник не належить до закладу контейнера.");

        if (!dto.SealIntact.HasValue ||
            !dto.InspectionConfirmed.HasValue)
            return BadRequest("Необхідно вказати результати огляду.");

        var acceptance = new Acceptance
        {
            BatchId = dto.BatchId,
            ContainerId = dto.ContainerId,
            UserId = dto.UserId,
            AcceptedAt = DateTime.UtcNow,
            SealIntact = dto.SealIntact.Value,
            SealPhotoPath = dto.SealPhotoPath,
            InspectionConfirmed = dto.InspectionConfirmed.Value,
            Notes = dto.Notes
        };

        _db.Acceptances.Add(acceptance);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = acceptance.AcceptanceId },
            ToDto(acceptance));
    }

    private static AcceptanceDto ToDto(Acceptance a) => new(
        a.AcceptanceId,
        a.BatchId,
        a.ContainerId,
        a.UserId,
        a.AcceptedAt,
        a.SealIntact,
        a.SealPhotoPath,
        a.InspectionConfirmed,
        a.Notes);
}
