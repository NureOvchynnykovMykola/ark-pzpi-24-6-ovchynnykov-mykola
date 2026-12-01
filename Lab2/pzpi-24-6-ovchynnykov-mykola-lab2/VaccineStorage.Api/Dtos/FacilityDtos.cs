using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Дані закладу, які повертає API.</summary>
public record FacilityDto(
    int FacilityId,
    string Name,
    string? Address,
    string TimeZone,
    DateTime CreatedAt);

/// <summary>Дані для створення або оновлення закладу.</summary>
public record FacilitySaveDto(
    [Required, StringLength(200)] string Name,
    [StringLength(300)] string? Address,
    [Required, StringLength(64)] string TimeZone);
