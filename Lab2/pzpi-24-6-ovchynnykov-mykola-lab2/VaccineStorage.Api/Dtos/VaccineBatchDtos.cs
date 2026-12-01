using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Дані партії вакцин, які повертає API.</summary>
public record VaccineBatchDto(
    int BatchId,
    string BatchCode,
    string VaccineName,
    string? Manufacturer,
    string LotNumber,
    DateOnly ExpiryDate,
    int? DosesCount,
    bool IsTraining,
    decimal MinTempC,
    decimal MaxTempC,
    int MaxExcursionMinutes,
    string? StorageInstructions,
    string Status,
    DateTime CreatedAt);

/// <summary>Дані для створення нової партії.</summary>
public record VaccineBatchCreateDto(
    [Required, StringLength(64)] string BatchCode,
    [Required, StringLength(150)] string VaccineName,
    [StringLength(150)] string? Manufacturer,
    [Required, StringLength(64)] string LotNumber,
    [Required] DateOnly ExpiryDate,
    [Range(0, int.MaxValue)] int? DosesCount,
    bool IsTraining,
    [Range(-90, 50)] decimal MinTempC,
    [Range(-90, 50)] decimal MaxTempC,
    [Range(0, 10080)] int MaxExcursionMinutes,
    string? StorageInstructions);

/// <summary>Дані для оновлення партії (додатково можна змінити статус).</summary>
public record VaccineBatchUpdateDto(
    [Required, StringLength(150)] string VaccineName,
    [StringLength(150)] string? Manufacturer,
    [Required, StringLength(64)] string LotNumber,
    [Required] DateOnly ExpiryDate,
    [Range(0, int.MaxValue)] int? DosesCount,
    bool IsTraining,
    [Range(-90, 50)] decimal MinTempC,
    [Range(-90, 50)] decimal MaxTempC,
    [Range(0, 10080)] int MaxExcursionMinutes,
    string? StorageInstructions,
    [Required, RegularExpression("^(Active|Quarantined|Released|WrittenOff)$")] string Status);
