using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class DoorEvent
{
    public long DoorEventId { get; set; }

    public int DeviceId { get; set; }

    public long SeqNo { get; set; }

    public DateTime OpenedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public virtual Device Device { get; set; } = null!;
}
