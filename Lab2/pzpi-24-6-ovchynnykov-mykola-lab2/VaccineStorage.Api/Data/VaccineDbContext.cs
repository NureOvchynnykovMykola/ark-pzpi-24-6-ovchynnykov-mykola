using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Data;

public partial class VaccineDbContext : DbContext
{
    public VaccineDbContext(DbContextOptions<VaccineDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Acceptance> Acceptances { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<BatchContainerAssignment> BatchContainerAssignments { get; set; }

    public virtual DbSet<Calibration> Calibrations { get; set; }

    public virtual DbSet<Container> Containers { get; set; }

    public virtual DbSet<Device> Devices { get; set; }

    public virtual DbSet<DoorEvent> DoorEvents { get; set; }

    public virtual DbSet<Facility> Facilities { get; set; }

    public virtual DbSet<Incident> Incidents { get; set; }

    public virtual DbSet<IncidentReport> IncidentReports { get; set; }

    public virtual DbSet<Measurement> Measurements { get; set; }

    public virtual DbSet<Probe> Probes { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<VaccineBatch> VaccineBatches { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Acceptance>(entity =>
        {
            entity.HasKey(e => e.AcceptanceId).HasName("acceptances_pkey");

            entity.ToTable("acceptances");

            entity.Property(e => e.AcceptanceId).HasColumnName("acceptance_id");
            entity.Property(e => e.AcceptedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("accepted_at");
            entity.Property(e => e.BatchId).HasColumnName("batch_id");
            entity.Property(e => e.ContainerId).HasColumnName("container_id");
            entity.Property(e => e.InspectionConfirmed).HasColumnName("inspection_confirmed");
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.SealIntact).HasColumnName("seal_intact");
            entity.Property(e => e.SealPhotoPath)
                .HasMaxLength(300)
                .HasColumnName("seal_photo_path");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Batch).WithMany(p => p.Acceptances)
                .HasForeignKey(d => d.BatchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("acceptances_batch_id_fkey");

            entity.HasOne(d => d.Container).WithMany(p => p.Acceptances)
                .HasForeignKey(d => d.ContainerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("acceptances_container_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.Acceptances)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("acceptances_user_id_fkey");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.AuditLogId).HasName("audit_log_pkey");

            entity.ToTable("audit_log");

            entity.Property(e => e.AuditLogId).HasColumnName("audit_log_id");
            entity.Property(e => e.Action)
                .HasMaxLength(50)
                .HasColumnName("action");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Details)
                .HasColumnType("jsonb")
                .HasColumnName("details");
            entity.Property(e => e.Entity)
                .HasMaxLength(50)
                .HasColumnName("entity");
            entity.Property(e => e.EntityId)
                .HasMaxLength(50)
                .HasColumnName("entity_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("audit_log_user_id_fkey");
        });

        modelBuilder.Entity<BatchContainerAssignment>(entity =>
        {
            entity.HasKey(e => e.ContainerAssignmentId).HasName("batch_container_assignments_pkey");

            entity.ToTable("batch_container_assignments");

            entity.Property(e => e.ContainerAssignmentId).HasColumnName("container_assignment_id");
            entity.Property(e => e.AssignedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("assigned_at");
            entity.Property(e => e.BatchId).HasColumnName("batch_id");
            entity.Property(e => e.ContainerId).HasColumnName("container_id");
            entity.Property(e => e.RemovedAt).HasColumnName("removed_at");

            entity.HasOne(d => d.Batch).WithMany(p => p.BatchContainerAssignments)
                .HasForeignKey(d => d.BatchId)
                .HasConstraintName("batch_container_assignments_batch_id_fkey");

            entity.HasOne(d => d.Container).WithMany(p => p.BatchContainerAssignments)
                .HasForeignKey(d => d.ContainerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("batch_container_assignments_container_id_fkey");
        });

        modelBuilder.Entity<Calibration>(entity =>
        {
            entity.HasKey(e => e.CalibrationId).HasName("calibrations_pkey");

            entity.ToTable("calibrations");

            entity.Property(e => e.CalibrationId).HasColumnName("calibration_id");
            entity.Property(e => e.CalibratedAt).HasColumnName("calibrated_at");
            entity.Property(e => e.CertificateNumber)
                .HasMaxLength(64)
                .HasColumnName("certificate_number");
            entity.Property(e => e.NextDueAt).HasColumnName("next_due_at");
            entity.Property(e => e.OffsetC)
                .HasPrecision(5, 2)
                .HasColumnName("offset_c");
            entity.Property(e => e.PerformedBy)
                .HasMaxLength(150)
                .HasColumnName("performed_by");
            entity.Property(e => e.ProbeId).HasColumnName("probe_id");
            entity.Property(e => e.ReferenceDevice)
                .HasMaxLength(100)
                .HasColumnName("reference_device");

            entity.HasOne(d => d.Probe).WithMany(p => p.Calibrations)
                .HasForeignKey(d => d.ProbeId)
                .HasConstraintName("calibrations_probe_id_fkey");
        });

        modelBuilder.Entity<Container>(entity =>
        {
            entity.HasKey(e => e.ContainerId).HasName("containers_pkey");

            entity.ToTable("containers");

            entity.HasIndex(e => e.QrCode, "containers_qr_code_key").IsUnique();

            entity.Property(e => e.ContainerId).HasColumnName("container_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .HasColumnName("description");
            entity.Property(e => e.FacilityId).HasColumnName("facility_id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.QrCode)
                .HasMaxLength(64)
                .HasColumnName("qr_code");
            entity.Property(e => e.Type)
                .HasMaxLength(20)
                .HasColumnName("type");

            entity.HasOne(d => d.Facility).WithMany(p => p.Containers)
                .HasForeignKey(d => d.FacilityId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("containers_facility_id_fkey");
        });

        modelBuilder.Entity<Device>(entity =>
        {
            entity.HasKey(e => e.DeviceId).HasName("devices_pkey");

            entity.ToTable("devices");

            entity.HasIndex(e => e.ContainerId, "devices_container_id_key").IsUnique();

            entity.HasIndex(e => e.SerialNumber, "devices_serial_number_key").IsUnique();

            entity.Property(e => e.DeviceId).HasColumnName("device_id");
            entity.Property(e => e.CertificateThumbprint)
                .HasMaxLength(128)
                .HasColumnName("certificate_thumbprint");
            entity.Property(e => e.ContainerId).HasColumnName("container_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.FirmwareVersion)
                .HasMaxLength(32)
                .HasColumnName("firmware_version");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.LastSeenAt).HasColumnName("last_seen_at");
            entity.Property(e => e.SerialNumber)
                .HasMaxLength(64)
                .HasColumnName("serial_number");

            entity.HasOne(d => d.Container).WithOne(p => p.Device)
                .HasForeignKey<Device>(d => d.ContainerId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("devices_container_id_fkey");
        });

        modelBuilder.Entity<DoorEvent>(entity =>
        {
            entity.HasKey(e => e.DoorEventId).HasName("door_events_pkey");

            entity.ToTable("door_events");

            entity.HasIndex(e => new { e.DeviceId, e.SeqNo }, "door_events_device_id_seq_no_key").IsUnique();

            entity.Property(e => e.DoorEventId).HasColumnName("door_event_id");
            entity.Property(e => e.ClosedAt).HasColumnName("closed_at");
            entity.Property(e => e.DeviceId).HasColumnName("device_id");
            entity.Property(e => e.OpenedAt).HasColumnName("opened_at");
            entity.Property(e => e.SeqNo).HasColumnName("seq_no");

            entity.HasOne(d => d.Device).WithMany(p => p.DoorEvents)
                .HasForeignKey(d => d.DeviceId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("door_events_device_id_fkey");
        });

        modelBuilder.Entity<Facility>(entity =>
        {
            entity.HasKey(e => e.FacilityId).HasName("facilities_pkey");

            entity.ToTable("facilities");

            entity.Property(e => e.FacilityId).HasColumnName("facility_id");
            entity.Property(e => e.Address)
                .HasMaxLength(300)
                .HasColumnName("address");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Name)
                .HasMaxLength(200)
                .HasColumnName("name");
            entity.Property(e => e.TimeZone)
                .HasMaxLength(64)
                .HasDefaultValueSql("'Europe/Kyiv'::character varying")
                .HasColumnName("time_zone");
        });

        modelBuilder.Entity<Incident>(entity =>
        {
            entity.HasKey(e => e.IncidentId).HasName("incidents_pkey");

            entity.ToTable("incidents");

            entity.Property(e => e.IncidentId).HasColumnName("incident_id");
            entity.Property(e => e.BatchId).HasColumnName("batch_id");
            entity.Property(e => e.ContainerId).HasColumnName("container_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.DurationMinutes).HasColumnName("duration_minutes");
            entity.Property(e => e.EndedAt).HasColumnName("ended_at");
            entity.Property(e => e.MaxTempC)
                .HasPrecision(5, 2)
                .HasColumnName("max_temp_c");
            entity.Property(e => e.MinTempC)
                .HasPrecision(5, 2)
                .HasColumnName("min_temp_c");
            entity.Property(e => e.ResolutionNote).HasColumnName("resolution_note");
            entity.Property(e => e.StartedAt).HasColumnName("started_at");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Open'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.Type)
                .HasMaxLength(20)
                .HasColumnName("type");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Batch).WithMany(p => p.Incidents)
                .HasForeignKey(d => d.BatchId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("incidents_batch_id_fkey");

            entity.HasOne(d => d.Container).WithMany(p => p.Incidents)
                .HasForeignKey(d => d.ContainerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("incidents_container_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.Incidents)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("incidents_user_id_fkey");
        });

        modelBuilder.Entity<IncidentReport>(entity =>
        {
            entity.HasKey(e => e.IncidentReportId).HasName("incident_reports_pkey");

            entity.ToTable("incident_reports");

            entity.HasIndex(e => e.IncidentId, "incident_reports_incident_id_key").IsUnique();

            entity.Property(e => e.IncidentReportId).HasColumnName("incident_report_id");
            entity.Property(e => e.ApprovedAt).HasColumnName("approved_at");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.FinalText).HasColumnName("final_text");
            entity.Property(e => e.IncidentId).HasColumnName("incident_id");
            entity.Property(e => e.LlmDraft).HasColumnName("llm_draft");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Incident).WithOne(p => p.IncidentReport)
                .HasForeignKey<IncidentReport>(d => d.IncidentId)
                .HasConstraintName("incident_reports_incident_id_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.IncidentReports)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("incident_reports_user_id_fkey");
        });

        modelBuilder.Entity<Measurement>(entity =>
        {
            entity.HasKey(e => e.MeasurementId).HasName("measurements_pkey");

            entity.ToTable("measurements");

            entity.HasIndex(e => new { e.DeviceId, e.RecordedAt }, "ix_measurements_device_time");

            entity.HasIndex(e => new { e.DeviceId, e.SeqNo }, "measurements_device_id_seq_no_key").IsUnique();

            entity.Property(e => e.MeasurementId).HasColumnName("measurement_id");
            entity.Property(e => e.DeviceId).HasColumnName("device_id");
            entity.Property(e => e.DoorOpen).HasColumnName("door_open");
            entity.Property(e => e.Probe1C)
                .HasPrecision(5, 2)
                .HasColumnName("probe1_c");
            entity.Property(e => e.Probe2C)
                .HasPrecision(5, 2)
                .HasColumnName("probe2_c");
            entity.Property(e => e.ReceivedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("received_at");
            entity.Property(e => e.RecordedAt).HasColumnName("recorded_at");
            entity.Property(e => e.SeqNo).HasColumnName("seq_no");

            entity.HasOne(d => d.Device).WithMany(p => p.Measurements)
                .HasForeignKey(d => d.DeviceId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("measurements_device_id_fkey");
        });

        modelBuilder.Entity<Probe>(entity =>
        {
            entity.HasKey(e => e.ProbeId).HasName("probes_pkey");

            entity.ToTable("probes");

            entity.HasIndex(e => new { e.DeviceId, e.Channel }, "probes_device_id_channel_key").IsUnique();

            entity.Property(e => e.ProbeId).HasColumnName("probe_id");
            entity.Property(e => e.Channel).HasColumnName("channel");
            entity.Property(e => e.DeviceId).HasColumnName("device_id");
            entity.Property(e => e.Model)
                .HasMaxLength(50)
                .HasColumnName("model");

            entity.HasOne(d => d.Device).WithMany(p => p.Probes)
                .HasForeignKey(d => d.DeviceId)
                .HasConstraintName("probes_device_id_fkey");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("users_pkey");

            entity.ToTable("users");

            entity.HasIndex(e => e.Email, "users_email_key").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.Email)
                .HasMaxLength(254)
                .HasColumnName("email");
            entity.Property(e => e.FacilityId).HasColumnName("facility_id");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.IsBlocked).HasColumnName("is_blocked");
            entity.Property(e => e.Locale)
                .HasMaxLength(10)
                .HasDefaultValueSql("'uk-UA'::character varying")
                .HasColumnName("locale");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(200)
                .HasColumnName("password_hash");
            entity.Property(e => e.Role)
                .HasMaxLength(20)
                .HasColumnName("role");
            entity.Property(e => e.TemperatureUnit)
                .HasMaxLength(1)
                .HasDefaultValueSql("'C'::bpchar")
                .HasColumnName("temperature_unit");
            entity.Property(e => e.TimeZone)
                .HasMaxLength(64)
                .HasDefaultValueSql("'Europe/Kyiv'::character varying")
                .HasColumnName("time_zone");

            entity.HasOne(d => d.Facility).WithMany(p => p.Users)
                .HasForeignKey(d => d.FacilityId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("users_facility_id_fkey");
        });

        modelBuilder.Entity<VaccineBatch>(entity =>
        {
            entity.HasKey(e => e.BatchId).HasName("vaccine_batches_pkey");

            entity.ToTable("vaccine_batches");

            entity.HasIndex(e => e.BatchCode, "vaccine_batches_batch_code_key").IsUnique();

            entity.Property(e => e.BatchId).HasColumnName("batch_id");
            entity.Property(e => e.BatchCode)
                .HasMaxLength(64)
                .HasColumnName("batch_code");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnName("created_at");
            entity.Property(e => e.DosesCount).HasColumnName("doses_count");
            entity.Property(e => e.ExpiryDate).HasColumnName("expiry_date");
            entity.Property(e => e.IsTraining).HasColumnName("is_training");
            entity.Property(e => e.LotNumber)
                .HasMaxLength(64)
                .HasColumnName("lot_number");
            entity.Property(e => e.Manufacturer)
                .HasMaxLength(150)
                .HasColumnName("manufacturer");
            entity.Property(e => e.MaxExcursionMinutes)
                .HasDefaultValue(30)
                .HasColumnName("max_excursion_minutes");
            entity.Property(e => e.MaxTempC)
                .HasPrecision(5, 2)
                .HasDefaultValue(8m)
                .HasColumnName("max_temp_c");
            entity.Property(e => e.MinTempC)
                .HasPrecision(5, 2)
                .HasDefaultValue(2m)
                .HasColumnName("min_temp_c");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Active'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.StorageInstructions).HasColumnName("storage_instructions");
            entity.Property(e => e.VaccineName)
                .HasMaxLength(150)
                .HasColumnName("vaccine_name");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
