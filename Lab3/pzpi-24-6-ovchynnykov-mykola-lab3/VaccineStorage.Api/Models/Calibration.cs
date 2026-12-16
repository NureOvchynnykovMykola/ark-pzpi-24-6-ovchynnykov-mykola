using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Calibration
{
    public int CalibrationId { get; set; }

    public int ProbeId { get; set; }

    public DateTime CalibratedAt { get; set; }

    public decimal OffsetC { get; set; }

    public string? ReferenceDevice { get; set; }

    public string? CertificateNumber { get; set; }

    public string? PerformedBy { get; set; }

    public DateOnly? NextDueAt { get; set; }

    public virtual Probe Probe { get; set; } = null!;
}
