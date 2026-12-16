using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Інформація про інцидент.</summary>
public record IncidentDto(
    int IncidentId,
    int? BatchId,
    int ContainerId,
    string Type,
    string Status,
    DateTime StartedAt,
    DateTime? EndedAt,
    decimal? MinTempC,
    decimal? MaxTempC,
    int? DurationMinutes,
    int? UserId,
    string? ResolutionNote,
    DateTime CreatedAt);

/// <summary>Дані для реєстрації інциденту.</summary>
public record IncidentCreateDto(
    [Range(1, int.MaxValue)] int? BatchId,
    [Range(1, int.MaxValue)] int ContainerId,
    [Required][MaxLength(20)] string Type,
    [Required] DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    [Range(-999.99, 999.99)] decimal? MinTempC,
    [Range(-999.99, 999.99)] decimal? MaxTempC);

/// <summary>Призначення відповідального працівника.</summary>
public record IncidentAssignDto(
    [Range(1, int.MaxValue)] int UserId);

/// <summary>Дані для завершення розгляду інциденту.</summary>
public record IncidentResolveDto(
    DateTimeOffset? EndedAt,
    [Required] string ResolutionNote);
