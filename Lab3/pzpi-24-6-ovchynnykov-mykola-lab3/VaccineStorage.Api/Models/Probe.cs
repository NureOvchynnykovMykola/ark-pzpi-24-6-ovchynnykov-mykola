using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Probe
{
    public int ProbeId { get; set; }

    public int DeviceId { get; set; }

    public short Channel { get; set; }

    public string? Model { get; set; }

    public virtual ICollection<Calibration> Calibrations { get; set; } = new List<Calibration>();

    public virtual Device Device { get; set; } = null!;
}
