using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

/// <summary>Управління звітами про інциденти.</summary>
[ApiController]
[Route("api/incident-reports")]
[Authorize(Roles = "Admin,MedicalWorker")]
public class IncidentReportsController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public IncidentReportsController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Отримання списку звітів.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<IncidentReportDto>>> GetAll(
        [FromQuery] int? incidentId,
        [FromQuery] bool? approved)
    {
        var query = _db.IncidentReports.AsNoTracking().AsQueryable();

        if (incidentId.HasValue)
            query = query.Where(r => r.IncidentId == incidentId.Value);

        if (approved.HasValue)
            query = query.Where(r =>
                r.ApprovedAt.HasValue == approved.Value);

        var reports = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return Ok(reports.Select(ToDto));
    }

    /// <summary>Отримання звіту за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncidentReportDto>> GetById(int id)
    {
        var report = await _db.IncidentReports.AsNoTracking()
            .FirstOrDefaultAsync(r => r.IncidentReportId == id);

        if (report is null)
            return NotFound("Звіт не знайдено.");

        return ToDto(report);
    }

    /// <summary>Створення чернетки звіту.</summary>
    [HttpPost]
    public async Task<ActionResult<IncidentReportDto>> Create(
        IncidentReportCreateDto dto)
    {
        if (!await _db.Incidents.AnyAsync(
            i => i.IncidentId == dto.IncidentId))
            return BadRequest("Інцидент не знайдено.");

        if (string.IsNullOrWhiteSpace(dto.LlmDraft))
            return BadRequest("Чернетка звіту не може бути порожньою.");

        if (await _db.IncidentReports.AnyAsync(
            r => r.IncidentId == dto.IncidentId))
            return Conflict("Звіт для цього інциденту вже існує.");

        var report = new IncidentReport
        {
            IncidentId = dto.IncidentId,
            LlmDraft = dto.LlmDraft,
            CreatedAt = DateTime.UtcNow
        };

        _db.IncidentReports.Add(report);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException pg &&
            pg.SqlState == PostgresErrorCodes.UniqueViolation &&
            pg.ConstraintName == "incident_reports_incident_id_key")
        {
            return Conflict("Звіт для цього інциденту вже існує.");
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = report.IncidentReportId },
            ToDto(report));
    }

    /// <summary>Редагування чернетки звіту.</summary>
    [HttpPatch("{id:int}/draft")]
    public async Task<ActionResult<IncidentReportDto>> UpdateDraft(
        int id, IncidentReportUpdateDto dto)
    {
        var report = await _db.IncidentReports.FindAsync(id);

        if (report is null)
            return NotFound("Звіт не знайдено.");

        if (report.ApprovedAt.HasValue)
            return Conflict("Затверджений звіт не можна редагувати.");

        if (string.IsNullOrWhiteSpace(dto.LlmDraft))
            return BadRequest("Чернетка звіту не може бути порожньою.");

        var updated = await _db.IncidentReports
            .Where(r => r.IncidentReportId == id &&
                        r.ApprovedAt == null)
            .ExecuteUpdateAsync(s =>
                s.SetProperty(r => r.LlmDraft, dto.LlmDraft));

        if (updated == 0)
            return Conflict("Звіт вже затверджено або видалено.");

        await _db.Entry(report).ReloadAsync();

        return Ok(ToDto(report));
    }

    /// <summary>Затвердження остаточного тексту звіту.</summary>
    [HttpPatch("{id:int}/approve")]
    public async Task<ActionResult<IncidentReportDto>> Approve(
        int id, IncidentReportApproveDto dto)
    {
        var report = await _db.IncidentReports
            .Include(r => r.Incident)
            .FirstOrDefaultAsync(r => r.IncidentReportId == id);

        if (report is null)
            return NotFound("Звіт не знайдено.");

        if (report.ApprovedAt.HasValue)
            return Conflict("Звіт вже затверджено.");

        var user = await _db.Users.FindAsync(dto.UserId);

        if (user is null)
            return BadRequest("Користувача не знайдено.");

        if (user.IsBlocked)
            return BadRequest("Користувача заблоковано.");

        if (report.Incident.UserId != dto.UserId)
            return BadRequest(
                "Звіт може затвердити лише відповідальний працівник.");

        if (string.IsNullOrWhiteSpace(dto.FinalText))
            return BadRequest("Остаточний текст не може бути порожнім.");

        var now = DateTime.UtcNow;

        var updated = await _db.IncidentReports
            .Where(r => r.IncidentReportId == id &&
                        r.ApprovedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.FinalText, dto.FinalText)
                .SetProperty(r => r.UserId, (int?)dto.UserId)
                .SetProperty(r => r.ApprovedAt, (DateTime?)now));

        if (updated == 0)
            return Conflict("Звіт вже затверджено або видалено.");

        await _db.Entry(report).ReloadAsync();

        return Ok(ToDto(report));
    }

    private static IncidentReportDto ToDto(IncidentReport r) => new(
        r.IncidentReportId,
        r.IncidentId,
        r.LlmDraft,
        r.FinalText,
        r.UserId,
        r.ApprovedAt,
        r.CreatedAt);
}
