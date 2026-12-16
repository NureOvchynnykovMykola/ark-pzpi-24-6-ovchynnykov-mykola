using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

[ApiController]
[Route("api/data")]
[Authorize(Roles = "Admin")]
public class DataExchangeController : ControllerBase
{
    private readonly VaccineDbContext _db;

    public DataExchangeController(VaccineDbContext db)
    {
        _db = db;
    }

    // Експорт JSON
    [HttpGet("export/json")]
    public async Task<IActionResult> ExportJson()
    {
        var batches = await _db.VaccineBatches
            .AsNoTracking()
            .OrderBy(b => b.BatchId)
            .ToListAsync();

        return Ok(batches.Select(b => new VaccineBatchCreateDto(
            b.BatchCode,
            b.VaccineName,
            b.Manufacturer,
            b.LotNumber,
            b.ExpiryDate,
            b.DosesCount,
            b.IsTraining,
            b.MinTempC,
            b.MaxTempC,
            b.MaxExcursionMinutes,
            b.StorageInstructions)));
    }

    // Експорт CSV
    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsv()
    {
        var batches = await _db.VaccineBatches
            .AsNoTracking()
            .OrderBy(b => b.BatchId)
            .ToListAsync();

        var csv = new StringBuilder();

        csv.AppendLine(
            "BatchCode,VaccineName,Manufacturer,LotNumber," +
            "ExpiryDate,DosesCount,IsTraining,MinTempC," +
            "MaxTempC,MaxExcursionMinutes,StorageInstructions");

        foreach (var b in batches)
        {
            csv.AppendLine(string.Join(",", new[]
            {
                Csv(b.BatchCode),
                Csv(b.VaccineName),
                Csv(b.Manufacturer),
                Csv(b.LotNumber),
                b.ExpiryDate.ToString("yyyy-MM-dd"),
                b.DosesCount?.ToString() ?? "",
                b.IsTraining.ToString(),
                b.MinTempC.ToString(CultureInfo.InvariantCulture),
                b.MaxTempC.ToString(CultureInfo.InvariantCulture),
                b.MaxExcursionMinutes.ToString(),
                Csv(b.StorageInstructions)
            }));
        }

        var bytes = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();

        return File(bytes, "text/csv", "vaccine_batches.csv");
    }

    // Імпорт JSON
    [HttpPost("import/json")]
    public async Task<IActionResult> ImportJson(
        List<VaccineBatchCreateDto> items)
    {
        if (items.Count == 0)
            return BadRequest("Список партій порожній.");

        var existingCodes = (await _db.VaccineBatches
            .Select(b => b.BatchCode)
            .ToListAsync()).ToHashSet();

        int imported = 0;
        int skipped = 0;

        foreach (var dto in items)
        {
            if (dto.MinTempC >= dto.MaxTempC ||
                dto.ExpiryDate == default)
            {
                return BadRequest(
                    $"Некоректні дані партії {dto.BatchCode}.");
            }

            if (!existingCodes.Add(dto.BatchCode))
            {
                skipped++;
                continue;
            }

            _db.VaccineBatches.Add(new VaccineBatch
            {
                BatchCode = dto.BatchCode,
                VaccineName = dto.VaccineName,
                Manufacturer = dto.Manufacturer,
                LotNumber = dto.LotNumber,
                ExpiryDate = dto.ExpiryDate,
                DosesCount = dto.DosesCount,
                IsTraining = dto.IsTraining,
                MinTempC = dto.MinTempC,
                MaxTempC = dto.MaxTempC,
                MaxExcursionMinutes = dto.MaxExcursionMinutes,
                StorageInstructions = dto.StorageInstructions,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            });

            imported++;
        }

        await _db.SaveChangesAsync();

        return Ok(new { imported, skipped });
    }

    private static string Csv(string? value)
    {
        value ??= "";

        if (value.Length > 0 &&
            "=+-@\t\r\n".Contains(value[0]))
        {
            value = "'" + value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}