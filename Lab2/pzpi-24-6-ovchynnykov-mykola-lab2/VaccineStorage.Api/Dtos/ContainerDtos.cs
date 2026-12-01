using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Дані контейнера, які повертає API.</summary>
public record ContainerDto(
    int ContainerId,
    int FacilityId,
    string Name,
    string QrCode,
    string Type,
    string? Description,
    DateTime CreatedAt);

/// <summary>Дані для створення або оновлення контейнера.</summary>
public record ContainerSaveDto(
    [Range(1, int.MaxValue)] int FacilityId,
    [Required, StringLength(100)] string Name,
    [Required, StringLength(64)] string QrCode,
    [Required, RegularExpression("^(Refrigerator|Freezer|TransportBox)$")] string Type,
    [StringLength(500)] string? Description);
