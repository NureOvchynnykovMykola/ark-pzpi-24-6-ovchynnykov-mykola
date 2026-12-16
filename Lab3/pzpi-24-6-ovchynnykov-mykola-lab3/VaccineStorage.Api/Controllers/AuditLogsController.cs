using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;

namespace VaccineStorage.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public AuditLogsController(VaccineDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var logs = await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Take(100)
            .Select(a => new
            {
                a.AuditLogId,
                a.UserId,
                a.Action,
                a.Entity,
                a.EntityId,
                a.Details,
                a.CreatedAt
            })
            .ToListAsync();

        return Ok(logs);
    }
}