using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Інформація про приймання партії вакцин.</summary>
public record AcceptanceDto(
    int AcceptanceId,
    int BatchId,
    int ContainerId,
    int UserId,
    DateTime AcceptedAt,
    bool SealIntact,
    string? SealPhotoPath,
    bool InspectionConfirmed,
    string? Notes);

/// <summary>Дані для реєстрації приймання партії вакцин.</summary>
public record AcceptanceCreateDto(
    [Range(1, int.MaxValue)] int BatchId,
    [Range(1, int.MaxValue)] int ContainerId,
    [Range(1, int.MaxValue)] int UserId,
    [Required] bool? SealIntact,
    [MaxLength(300)] string? SealPhotoPath,
    [Required] bool? InspectionConfirmed,
    string? Notes);
