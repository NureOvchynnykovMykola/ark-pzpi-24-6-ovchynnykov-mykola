using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Запис про калібрування зонда.</summary>
public record CalibrationDto(
    int CalibrationId,
    int ProbeId,
    DateTime CalibratedAt,
    decimal OffsetC,
    string? ReferenceDevice,
    string? CertificateNumber,
    string? PerformedBy,
    DateOnly? NextDueAt);

/// <summary>Дані для додавання калібрування.</summary>
public record CalibrationCreateDto(
    [Required] DateTimeOffset CalibratedAt,
    [Range(-10, 10)] decimal OffsetC,
    [StringLength(100)] string? ReferenceDevice,
    [StringLength(64)] string? CertificateNumber,
    [StringLength(150)] string? PerformedBy,
    DateOnly? NextDueAt);
