using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class VaccineBatch
{
    public int BatchId { get; set; }

    public string BatchCode { get; set; } = null!;

    public string VaccineName { get; set; } = null!;

    public string? Manufacturer { get; set; }

    public string LotNumber { get; set; } = null!;

    public DateOnly ExpiryDate { get; set; }

    public int? DosesCount { get; set; }

    public bool IsTraining { get; set; }

    public decimal MinTempC { get; set; }

    public decimal MaxTempC { get; set; }

    public int MaxExcursionMinutes { get; set; }

    public string? StorageInstructions { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Acceptance> Acceptances { get; set; } = new List<Acceptance>();

    public virtual ICollection<BatchContainerAssignment> BatchContainerAssignments { get; set; } = new List<BatchContainerAssignment>();

    public virtual ICollection<Incident> Incidents { get; set; } = new List<Incident>();
}
