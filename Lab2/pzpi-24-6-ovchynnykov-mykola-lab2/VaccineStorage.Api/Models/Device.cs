using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Device
{
    public int DeviceId { get; set; }

    public int? ContainerId { get; set; }

    public string SerialNumber { get; set; } = null!;

    public string? FirmwareVersion { get; set; }

    public string? CertificateThumbprint { get; set; }

    public bool IsActive { get; set; }

    public DateTime? LastSeenAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Container? Container { get; set; }

    public virtual ICollection<DoorEvent> DoorEvents { get; set; } = new List<DoorEvent>();

    public virtual ICollection<Measurement> Measurements { get; set; } = new List<Measurement>();

    public virtual ICollection<Probe> Probes { get; set; } = new List<Probe>();
}
