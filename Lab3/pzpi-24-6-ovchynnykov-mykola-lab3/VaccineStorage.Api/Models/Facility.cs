using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class Facility
{
    public int FacilityId { get; set; }

    public string Name { get; set; } = null!;

    public string? Address { get; set; }

    public string TimeZone { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Container> Containers { get; set; } = new List<Container>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
