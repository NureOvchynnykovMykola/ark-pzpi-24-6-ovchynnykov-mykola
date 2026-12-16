using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Запис температурного вимірювання.</summary>
public record MeasurementDto(
    long MeasurementId,
    int DeviceId,
    long SeqNo,
    DateTime RecordedAt,
    DateTime ReceivedAt,
    decimal? Probe1C,
    decimal? Probe2C,
    bool DoorOpen);

/// <summary>Дані для реєстрації вимірювання.</summary>
public record MeasurementCreateDto(
    [Range(typeof(long), "0", "9223372036854775807")]
    long SeqNo,
    [Required] DateTimeOffset RecordedAt,
    [Range(-999.99, 999.99)] decimal? Probe1C,
    [Range(-999.99, 999.99)] decimal? Probe2C,
    bool DoorOpen);
