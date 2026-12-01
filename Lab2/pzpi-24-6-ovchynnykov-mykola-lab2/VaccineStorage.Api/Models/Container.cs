using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Container
{
    public int ContainerId { get; set; }

    public int FacilityId { get; set; }

    public string Name { get; set; } = null!;

    public string QrCode { get; set; } = null!;

    public string Type { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Acceptance> Acceptances { get; set; } = new List<Acceptance>();

    public virtual ICollection<BatchContainerAssignment> BatchContainerAssignments { get; set; } = new List<BatchContainerAssignment>();

    public virtual Device? Device { get; set; }

    public virtual Facility Facility { get; set; } = null!;

    public virtual ICollection<Incident> Incidents { get; set; } = new List<Incident>();
}
