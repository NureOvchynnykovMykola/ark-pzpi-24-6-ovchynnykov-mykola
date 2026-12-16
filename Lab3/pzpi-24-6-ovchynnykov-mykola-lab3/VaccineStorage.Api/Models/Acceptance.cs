using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Acceptance
{
    public int AcceptanceId { get; set; }

    public int BatchId { get; set; }

    public int ContainerId { get; set; }

    public int UserId { get; set; }

    public DateTime AcceptedAt { get; set; }

    public bool SealIntact { get; set; }

    public string? SealPhotoPath { get; set; }

    public bool InspectionConfirmed { get; set; }

    public string? Notes { get; set; }

    public virtual VaccineBatch Batch { get; set; } = null!;

    public virtual Container Container { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
