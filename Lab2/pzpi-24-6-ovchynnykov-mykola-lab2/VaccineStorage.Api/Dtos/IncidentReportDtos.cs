using System.ComponentModel.DataAnnotations;

namespace VaccineStorage.Api.Dtos;

/// <summary>Інформація про звіт щодо інциденту.</summary>
public record IncidentReportDto(
    int IncidentReportId,
    int IncidentId,
    string? LlmDraft,
    string? FinalText,
    int? UserId,
    DateTime? ApprovedAt,
    DateTime CreatedAt);

/// <summary>Дані для створення чернетки звіту.</summary>
public record IncidentReportCreateDto(
    [Range(1, int.MaxValue)] int IncidentId,
    [Required] string LlmDraft);

/// <summary>Дані для редагування чернетки.</summary>
public record IncidentReportUpdateDto(
    [Required] string LlmDraft);

/// <summary>Дані для затвердження звіту.</summary>
public record IncidentReportApproveDto(
    [Range(1, int.MaxValue)] int UserId,
    [Required] string FinalText);
