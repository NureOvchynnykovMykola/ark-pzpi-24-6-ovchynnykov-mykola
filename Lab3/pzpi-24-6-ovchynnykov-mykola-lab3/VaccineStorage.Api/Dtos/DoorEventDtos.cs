using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Запис про відкривання дверцят.</summary>
public record DoorEventDto(
    long DoorEventId,
    int DeviceId,
    long SeqNo,
    DateTime OpenedAt,
    DateTime? ClosedAt);

/// <summary>Дані для реєстрації відкривання.</summary>
public record DoorEventCreateDto(
    [Range(typeof(long), "0", "9223372036854775807")]
    long SeqNo,
    [Required] DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt);

/// <summary>Дані для фіксації закривання.</summary>
public record DoorEventCloseDto(
    [Required] DateTimeOffset ClosedAt);
