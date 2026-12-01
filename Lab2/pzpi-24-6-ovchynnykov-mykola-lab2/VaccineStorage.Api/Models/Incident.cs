using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Incident
{
    public int IncidentId { get; set; }

    public int? BatchId { get; set; }

    public int ContainerId { get; set; }

    public string Type { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public decimal? MinTempC { get; set; }

    public decimal? MaxTempC { get; set; }

    public int? DurationMinutes { get; set; }

    public int? UserId { get; set; }

    public string? ResolutionNote { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual VaccineBatch? Batch { get; set; }

    public virtual Container Container { get; set; } = null!;

    public virtual IncidentReport? IncidentReport { get; set; }

    public virtual User? User { get; set; }
}
