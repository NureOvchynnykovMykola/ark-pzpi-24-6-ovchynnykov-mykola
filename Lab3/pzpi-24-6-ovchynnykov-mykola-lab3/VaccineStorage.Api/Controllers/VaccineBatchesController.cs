using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Dtos;
using VaccineStorage.Api.Models;
using VaccineStorage.Api.Services;

namespace VaccineStorage.Api.Controllers;

/// <summary>Реєстр партій вакцин.</summary>
[ApiController]
[Route("api/batches")]
[Authorize(Roles = "Admin,Operator")]
public class VaccineBatchesController : ControllerBase
{
    private readonly VaccineDbContext _db;
    private readonly TemperatureAnalysisService _temperatureAnalysis;

    public VaccineBatchesController(
        VaccineDbContext db,
        TemperatureAnalysisService temperatureAnalysis)
    {
        _db = db;
        _temperatureAnalysis = temperatureAnalysis;
    }

    /// <summary>Список партій з необов'язковими фільтрами.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<VaccineBatchDto>>> GetAll(
        [FromQuery] bool? isTraining, [FromQuery] string? status)
    {
        var query = _db.VaccineBatches.AsNoTracking().AsQueryable();

        if (isTraining.HasValue)
            query = query.Where(b => b.IsTraining == isTraining.Value);
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(b => b.Status == status);

        var batches = await query.OrderBy(b => b.BatchId).ToListAsync();
        return Ok(batches.Select(ToDto));
    }

    /// <summary>Одна партія за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VaccineBatchDto>> GetById(int id)
    {
        var batch = await _db.VaccineBatches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.BatchId == id);
        if (batch is null)
            return NotFound();
        return ToDto(batch);
    }

    /// <summary>Пошук партії за кодом (QR-кодом).</summary>
    [HttpGet("by-code/{code}")]
    public async Task<ActionResult<VaccineBatchDto>> GetByCode(string code)
    {
        var batch = await _db.VaccineBatches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.BatchCode == code);
        if (batch is null)
            return NotFound();
        return ToDto(batch);
    }

    /// <summary>Створення нової партії.</summary>
    [HttpPost]
    public async Task<ActionResult<VaccineBatchDto>> Create(VaccineBatchCreateDto dto)
    {
        if (dto.MinTempC >= dto.MaxTempC)
            return BadRequest("Мінімальна температура має бути меншою за максимальну.");
        if (await _db.VaccineBatches.AnyAsync(b => b.BatchCode == dto.BatchCode))
            return Conflict($"Партія з кодом '{dto.BatchCode}' вже існує.");

        var batch = new VaccineBatch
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
        };

        _db.VaccineBatches.Add(batch);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = batch.BatchId }, ToDto(batch));
    }

    /// <summary>Оновлення партії.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<VaccineBatchDto>> Update(int id, VaccineBatchUpdateDto dto)
    {
        if (dto.MinTempC >= dto.MaxTempC)
            return BadRequest("Мінімальна температура має бути меншою за максимальну.");

        var batch = await _db.VaccineBatches.FindAsync(id);
        if (batch is null)
            return NotFound();

        batch.VaccineName = dto.VaccineName;
        batch.Manufacturer = dto.Manufacturer;
        batch.LotNumber = dto.LotNumber;
        batch.ExpiryDate = dto.ExpiryDate;
        batch.DosesCount = dto.DosesCount;
        batch.IsTraining = dto.IsTraining;
        batch.MinTempC = dto.MinTempC;
        batch.MaxTempC = dto.MaxTempC;
        batch.MaxExcursionMinutes = dto.MaxExcursionMinutes;
        batch.StorageInstructions = dto.StorageInstructions;
        batch.Status = dto.Status;

        await _db.SaveChangesAsync();
        return ToDto(batch);
    }

    /// <summary>Видалення партії (можливе лише без пов'язаних інцидентів і приймань).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var batch = await _db.VaccineBatches.FindAsync(id);
        if (batch is null)
            return NotFound();

        _db.VaccineBatches.Remove(batch);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict("Партію неможливо видалити: для неї вже є інциденти або записи приймання.");
        }
        return NoContent();
    }

    /// <summary>Середня кінетична температура партії.</summary>
    [HttpGet("{id:int}/mkt")]
    public async Task<IActionResult> GetMkt(int id)
    {
        if (!await _db.VaccineBatches.AnyAsync(b => b.BatchId == id))
            return NotFound("Партію вакцин не знайдено.");

        var mkt = await _temperatureAnalysis.GetBatchMktAsync(id);

        return Ok(new
        {
            batchId = id,
            mktC = mkt
        });
    }

    private static VaccineBatchDto ToDto(VaccineBatch b) => new(
        b.BatchId, b.BatchCode, b.VaccineName, b.Manufacturer, b.LotNumber,
        b.ExpiryDate, b.DosesCount, b.IsTraining, b.MinTempC, b.MaxTempC,
        b.MaxExcursionMinutes, b.StorageInstructions, b.Status, b.CreatedAt);
}
