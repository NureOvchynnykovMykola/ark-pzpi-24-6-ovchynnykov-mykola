using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Розміщення партії в контейнері.</summary>
public record AssignmentDto(
    int ContainerAssignmentId,
    int BatchId,
    int ContainerId,
    DateTime AssignedAt,
    DateTime? RemovedAt);

/// <summary>Дані для розміщення партії в контейнері.</summary>
public record AssignmentCreateDto(
    [Range(1, int.MaxValue)] int BatchId,
    [Range(1, int.MaxValue)] int ContainerId);
