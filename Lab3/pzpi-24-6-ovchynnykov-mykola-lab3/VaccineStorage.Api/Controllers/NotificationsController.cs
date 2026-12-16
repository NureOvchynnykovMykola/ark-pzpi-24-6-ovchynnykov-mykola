using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;

namespace VaccineStorage.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public NotificationsController(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>Отримання актуальних сповіщень.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var incidents = await _db.Incidents
            .AsNoTracking()
            .Where(i => i.Status != "Closed")
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        var notifications = incidents.Select(i => new
        {
            notificationId = i.IncidentId,
            incidentId = i.IncidentId,
            containerId = i.ContainerId,
            batchId = i.BatchId,
            type = i.Type,
            message = i.Type switch
            {
                "Excursion" =>
                    "Порушення температурного режиму.",
                "ProbeFault" =>
                    "Виявлено несправність температурних зондів.",
                "ConnectionLoss" =>
                    "Втрачено зв'язок із пристроєм.",
                _ => "Зареєстровано інцидент."
            },
            status = i.Status,
            createdAt = i.CreatedAt
        });

        return Ok(notifications);
    }
}