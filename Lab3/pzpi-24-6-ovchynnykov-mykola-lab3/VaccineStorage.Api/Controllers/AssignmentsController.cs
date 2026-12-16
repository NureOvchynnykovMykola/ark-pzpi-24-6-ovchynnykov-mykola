using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

/// <summary>Розміщення партій вакцин у контейнерах (прив'язка контейнерів до партій).</summary>
[ApiController]
[Route("api/assignments")]
[Authorize(Roles = "Admin,Operator")]
public class AssignmentsController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public AssignmentsController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Історія розміщень з фільтрами за партією, контейнером і лише поточними.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetAll(
        [FromQuery] int? batchId, [FromQuery] int? containerId, [FromQuery] bool activeOnly = false)
    {
        var query = _db.BatchContainerAssignments.AsNoTracking().AsQueryable();
        if (batchId.HasValue)
            query = query.Where(a => a.BatchId == batchId.Value);
        if (containerId.HasValue)
            query = query.Where(a => a.ContainerId == containerId.Value);
        if (activeOnly)
            query = query.Where(a => a.RemovedAt == null);

        var assignments = await query.OrderByDescending(a => a.AssignedAt).ToListAsync();
        return Ok(assignments.Select(ToDto));
    }

    /// <summary>Розміщення партії в контейнері.</summary>
    [HttpPost]
    public async Task<ActionResult<AssignmentDto>> Create(AssignmentCreateDto dto)
    {
        if (!await _db.VaccineBatches.AnyAsync(b => b.BatchId == dto.BatchId))
            return BadRequest($"Партія з ідентифікатором {dto.BatchId} не існує.");
        if (!await _db.Containers.AnyAsync(c => c.ContainerId == dto.ContainerId))
            return BadRequest($"Контейнер з ідентифікатором {dto.ContainerId} не існує.");
        if (await _db.BatchContainerAssignments.AnyAsync(a => a.BatchId == dto.BatchId && a.RemovedAt == null))
            return Conflict("Партія вже розміщена в контейнері. Спочатку завершіть поточне розміщення.");

        var assignment = new BatchContainerAssignment
        {
            BatchId = dto.BatchId,
            ContainerId = dto.ContainerId,
            AssignedAt = DateTime.UtcNow
        };

        _db.BatchContainerAssignments.Add(assignment);
        await _db.SaveChangesAsync();

        return Created($"api/assignments/{assignment.ContainerAssignmentId}", ToDto(assignment));
    }

    /// <summary>Завершення розміщення: партію вилучено з контейнера.</summary>
    [HttpPost("{id:int}/remove")]
    public async Task<ActionResult<AssignmentDto>> Remove(int id)
    {
        var assignment = await _db.BatchContainerAssignments.FindAsync(id);
        if (assignment is null)
            return NotFound();
        if (assignment.RemovedAt is not null)
            return Conflict("Це розміщення вже завершено.");

        assignment.RemovedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ToDto(assignment);
    }

    private static AssignmentDto ToDto(BatchContainerAssignment a) =>
        new(a.ContainerAssignmentId, a.BatchId, a.ContainerId, a.AssignedAt, a.RemovedAt);
}
