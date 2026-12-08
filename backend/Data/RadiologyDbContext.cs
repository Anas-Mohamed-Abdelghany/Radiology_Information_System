using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Models;

namespace RadiologyHis.Api.Data;

public class RadiologyDbContext : DbContext
{
    public RadiologyDbContext(DbContextOptions<RadiologyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<PatientAuditEntry> PatientAuditTrail => Set<PatientAuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients");

            entity.HasKey(p => p.PatientId);
            entity.Property(p => p.PatientId)
                  .HasColumnName("patient_id")
                  .ValueGeneratedOnAdd();

            entity.Property(p => p.FullName)
                  .HasColumnName("full_name")
                  .HasMaxLength(120)
                  .IsRequired();

            entity.Property(p => p.DateOfBirth)
                  .HasColumnName("date_of_birth")
                  .IsRequired();

            entity.Property(p => p.ContactInfo)
                  .HasColumnName("contact_info")
                  .HasMaxLength(150)
                  .IsRequired();

            entity.Property(p => p.PhotoPath)
                  .HasColumnName("photo_path")
                  .HasMaxLength(500)
                  .IsRequired();

            entity.Property(p => p.CreatedAt)
                  .HasColumnName("created_at")
                  .HasDefaultValueSql("NOW()");

            entity.Property(p => p.UpdatedAt)
                  .HasColumnName("updated_at")
                  .HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<Staff>(entity =>
        {
            entity.ToTable("staff");

            entity.HasKey(s => s.StaffId);
            entity.Property(s => s.StaffId)
                  .HasColumnName("staff_id")
                  .ValueGeneratedOnAdd();

            entity.Property(s => s.Email)
                  .HasColumnName("email")
                  .HasMaxLength(255)
                  .IsRequired();

            entity.Property(s => s.PasswordHash)
                  .HasColumnName("password_hash")
                  .HasMaxLength(255)
                  .IsRequired();

            entity.Property(s => s.FullName)
                  .HasColumnName("full_name")
                  .HasMaxLength(120)
                  .IsRequired();

            entity.Property(s => s.Role)
                  .HasColumnName("role")
                  .HasMaxLength(30)
                  .IsRequired();

            entity.Property(s => s.CreatedAt)
                  .HasColumnName("created_at")
                  .HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<PatientAuditEntry>(entity =>
        {
            entity.ToTable("patient_audit_trail");
            entity.HasKey(a => a.AuditId);
            entity.Property(a => a.AuditId)
                  .HasColumnName("audit_id")
                  .ValueGeneratedOnAdd();

            entity.Property(a => a.PatientId)
                  .HasColumnName("patient_id");

            entity.Property(a => a.Action)
                  .HasColumnName("action")
                  .HasMaxLength(20)
                  .IsRequired();
                  
            entity.Property(a => a.StaffId)
                  .HasColumnName("staff_id");

            entity.Property(a => a.StaffName)
                  .HasColumnName("staff_name")
                  .HasMaxLength(120)
                  .IsRequired();

            entity.Property(a => a.StaffEmail)
                  .HasColumnName("staff_email")
                  .HasMaxLength(255)
                  .IsRequired();

            entity.Property(a => a.OccurredAt)
                  .HasColumnName("occurred_at")
                  .HasDefaultValueSql("NOW()");
        });
    }
}
