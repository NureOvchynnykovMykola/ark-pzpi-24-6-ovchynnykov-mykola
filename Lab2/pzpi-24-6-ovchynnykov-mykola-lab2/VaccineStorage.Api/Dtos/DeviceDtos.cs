using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Температурний зонд пристрою.</summary>
public record ProbeDto(int ProbeId, short Channel, string? Model);

/// <summary>Дані IoT-пристрою разом із його зондами.</summary>
public record DeviceDto(
    int DeviceId,
    int? ContainerId,
    string SerialNumber,
    string? FirmwareVersion,
    bool IsActive,
    DateTime? LastSeenAt,
    DateTime CreatedAt,
    IEnumerable<ProbeDto> Probes);

/// <summary>Реєстрація нового пристрою. Два зонди створюються автоматично.</summary>
public record DeviceCreateDto(
    [Required, StringLength(64)] string SerialNumber,
    [StringLength(32)] string? FirmwareVersion,
    int? ContainerId,
    [StringLength(50)] string? ProbeModel);

/// <summary>Оновлення пристрою: прив'язка до контейнера, версія прошивки, активність.</summary>
public record DeviceUpdateDto(
    int? ContainerId,
    [StringLength(32)] string? FirmwareVersion,
    bool IsActive);
