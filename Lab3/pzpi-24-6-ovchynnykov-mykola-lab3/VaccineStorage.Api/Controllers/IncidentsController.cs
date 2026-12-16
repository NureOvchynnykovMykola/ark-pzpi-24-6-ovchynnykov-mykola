using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;
using VaccineStorage.Api.Services;

namespace VaccineStorage.Api.Controllers;

/// <summary>Управління інцидентами зберігання вакцин.</summary>
[ApiController]
[Route("api/incidents")]
[Authorize(Roles = "Admin,MedicalWorker")]
public class IncidentsController : ControllerBase
{
    private readonly VaccineDbContext _db;
    private readonly GeminiService _gemini;

    public IncidentsController(
        VaccineDbContext db,
        GeminiService gemini)
    {
        _db = db;
        _gemini = gemini;
    }

    /// <summary>Отримання списку інцидентів.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<IncidentDto>>> GetAll(
        [FromQuery] int? batchId,
        [FromQuery] int? containerId,
        [FromQuery] string? type,
        [FromQuery] string? status)
    {
        var query = _db.Incidents.AsNoTracking().AsQueryable();

        if (batchId.HasValue)
            query = query.Where(i => i.BatchId == batchId.Value);

        if (containerId.HasValue)
            query = query.Where(i => i.ContainerId == containerId.Value);

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(i => i.Type == type);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(i => i.Status == status);

        var incidents = await query
            .OrderByDescending(i => i.StartedAt)
            .ToListAsync();

        return Ok(incidents.Select(ToDto));
    }

    /// <summary>Отримання інциденту за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncidentDto>> GetById(int id)
    {
        var incident = await _db.Incidents.AsNoTracking()
            .FirstOrDefaultAsync(i => i.IncidentId == id);

        if (incident is null)
            return NotFound("Інцидент не знайдено.");

        return ToDto(incident);
    }

    /// <summary>Реєстрація нового інциденту.</summary>
    [HttpPost]
    public async Task<ActionResult<IncidentDto>> Create(
        IncidentCreateDto dto)
    {
        if (dto.Type is not ("Excursion" or "ProbeFault" or "ConnectionLoss"))
            return BadRequest("Некоректний тип інциденту.");

        if (!await _db.Containers.AnyAsync(
            c => c.ContainerId == dto.ContainerId))
            return BadRequest("Контейнер не знайдено.");

        if (dto.BatchId.HasValue &&
            !await _db.VaccineBatches.AnyAsync(
                b => b.BatchId == dto.BatchId.Value))
            return BadRequest("Партію вакцин не знайдено.");

        if (dto.StartedAt == default)
            return BadRequest("Не вказано час початку інциденту.");

        if (dto.EndedAt.HasValue && dto.EndedAt < dto.StartedAt)
            return BadRequest("Некоректний час завершення інциденту.");

        if (dto.MinTempC.HasValue && dto.MaxTempC.HasValue &&
            dto.MinTempC > dto.MaxTempC)
            return BadRequest("Некоректний температурний діапазон.");

        var incident = new Incident
        {
            BatchId = dto.BatchId,
            ContainerId = dto.ContainerId,
            Type = dto.Type,
            Status = "Open",
            StartedAt = dto.StartedAt.UtcDateTime,
            EndedAt = dto.EndedAt?.UtcDateTime,
            MinTempC = dto.MinTempC,
            MaxTempC = dto.MaxTempC,
            DurationMinutes = dto.EndedAt.HasValue
                ? (int)(dto.EndedAt.Value - dto.StartedAt).TotalMinutes
                : null,
            CreatedAt = DateTime.UtcNow
        };

        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = incident.IncidentId },
            ToDto(incident));
    }

    /// <summary>Призначення відповідального працівника.</summary>
    [HttpPatch("{id:int}/assign")]
    public async Task<ActionResult<IncidentDto>> Assign(
        int id, IncidentAssignDto dto)
    {
        var incident = await _db.Incidents.FindAsync(id);

        if (incident is null)
            return NotFound("Інцидент не знайдено.");

        if (incident.Status == "Closed")
            return Conflict("Інцидент вже закрито.");

        var user = await _db.Users.FindAsync(dto.UserId);

        if (user is null)
            return BadRequest("Користувача не знайдено.");

        if (user.IsBlocked)
            return BadRequest("Користувача заблоковано.");

        incident.UserId = user.UserId;
        incident.Status = "UnderReview";

        await _db.SaveChangesAsync();

        return Ok(ToDto(incident));
    }

    /// <summary>Завершення розгляду інциденту.</summary>
    [HttpPatch("{id:int}/resolve")]
    public async Task<ActionResult<IncidentDto>> Resolve(
        int id, IncidentResolveDto dto)
    {
        var incident = await _db.Incidents.FindAsync(id);

        if (incident is null)
            return NotFound("Інцидент не знайдено.");

        if (incident.Status != "UnderReview" ||
            !incident.UserId.HasValue)
            return Conflict("Інцидент не перебуває на розгляді.");

        if (string.IsNullOrWhiteSpace(dto.ResolutionNote))
            return BadRequest("Необхідно вказати результати перевірки.");

        var endedAt = dto.EndedAt?.UtcDateTime
            ?? incident.EndedAt;

        if (!endedAt.HasValue)
            return BadRequest("Необхідно вказати час завершення порушення.");

        if (endedAt.Value < incident.StartedAt)
            return BadRequest("Некоректний час завершення інциденту.");

        incident.EndedAt = endedAt;
        incident.DurationMinutes =
            (int)(endedAt.Value - incident.StartedAt).TotalMinutes;

        incident.ResolutionNote = dto.ResolutionNote;
        incident.Status = "Closed";

        await _db.SaveChangesAsync();

        return Ok(ToDto(incident));
    }

    /// <summary>Генерація чернетки звіту про інцидент.</summary>
    [HttpPost("{id:int}/report")]
    public async Task<IActionResult> GenerateReport(int id)
    {
        var incident = await _db.Incidents
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.IncidentId == id);

        if (incident is null)
            return NotFound("Інцидент не знайдено.");

        var batch = incident.BatchId.HasValue
            ? await _db.VaccineBatches
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    b => b.BatchId == incident.BatchId.Value)
            : null;

        var prompt = $"""
        Сформуй коротку чернетку звіту українською мовою
        про інцидент зберігання вакцин.

        Тип інциденту: {incident.Type}
        Початок: {incident.StartedAt:O}
        Завершення: {incident.EndedAt:O}
        Тривалість у хвилинах: {incident.DurationMinutes}
        Мінімальна температура: {incident.MinTempC}
        Максимальна температура: {incident.MaxTempC}
        Допустима мінімальна температура: {batch?.MinTempC}
        Допустима максимальна температура: {batch?.MaxTempC}
        Допустима тривалість порушення:
        {batch?.MaxExcursionMinutes}

        Структура звіту:
        1. Опис інциденту.
        2. Аналіз температурних показників.
        3. Рекомендовані дії відповідального працівника.

        Не вигадуй відсутні дані.
        Не визначай придатність вакцин до використання.
        Зазнач, що звіт потребує перевірки працівником.
        """;

        try
        {
            var report = await _gemini.GenerateReportAsync(prompt);

            return Ok(new
            {
                incidentId = id,
                report,
                isDraft = true
            });
        }
        catch (Exception ex) when (
            ex is HttpRequestException or
            InvalidOperationException or
            TaskCanceledException)
        {
            Console.WriteLine(ex.ToString());

            return StatusCode(502,
                "Не вдалося отримати звіт від Gemini.");
        }
    }

    private static IncidentDto ToDto(Incident i) => new(
        i.IncidentId,
        i.BatchId,
        i.ContainerId,
        i.Type,
        i.Status,
        i.StartedAt,
        i.EndedAt,
        i.MinTempC,
        i.MaxTempC,
        i.DurationMinutes,
        i.UserId,
        i.ResolutionNote,
        i.CreatedAt);
}
