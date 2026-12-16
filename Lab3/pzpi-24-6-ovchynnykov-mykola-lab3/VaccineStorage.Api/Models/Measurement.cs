using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Measurement
{
    public long MeasurementId { get; set; }

    public int DeviceId { get; set; }

    public long SeqNo { get; set; }

    public DateTime RecordedAt { get; set; }

    public DateTime ReceivedAt { get; set; }

    public decimal? Probe1C { get; set; }

    public decimal? Probe2C { get; set; }

    public bool DoorOpen { get; set; }

    public virtual Device Device { get; set; } = null!;
}
