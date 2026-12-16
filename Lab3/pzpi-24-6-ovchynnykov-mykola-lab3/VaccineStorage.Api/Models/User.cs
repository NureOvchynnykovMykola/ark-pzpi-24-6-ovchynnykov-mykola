using System;
using System.Collections.Generic;

namespace VaccineStorage.Api.Models;

public partial class User
{
    public int UserId { get; set; }

    public int? FacilityId { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string Locale { get; set; } = null!;

    public string TimeZone { get; set; } = null!;

    public char TemperatureUnit { get; set; }

    public bool IsBlocked { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Acceptance> Acceptances { get; set; } = new List<Acceptance>();

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual Facility? Facility { get; set; }

    public virtual ICollection<IncidentReport> IncidentReports { get; set; } = new List<IncidentReport>();

    public virtual ICollection<Incident> Incidents { get; set; } = new List<Incident>();
}
