using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class IncidentReport
{
    public int IncidentReportId { get; set; }

    public int IncidentId { get; set; }

    public string? LlmDraft { get; set; }

    public string? FinalText { get; set; }

    public int? UserId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Incident Incident { get; set; } = null!;

    public virtual User? User { get; set; }
}
