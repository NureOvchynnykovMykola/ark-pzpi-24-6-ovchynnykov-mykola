using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class BatchContainerAssignment
{
    public int ContainerAssignmentId { get; set; }

    public int BatchId { get; set; }

    public int ContainerId { get; set; }

    public DateTime AssignedAt { get; set; }

    public DateTime? RemovedAt { get; set; }

    public virtual VaccineBatch Batch { get; set; } = null!;

    public virtual Container Container { get; set; } = null!;
}
