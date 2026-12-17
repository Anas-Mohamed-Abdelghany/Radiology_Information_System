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

    public DbSet<RadiologyWorkflow> RadiologyWorkflows => Set<RadiologyWorkflow>();
    public DbSet<DepartmentFile> DepartmentFiles => Set<DepartmentFile>();
    public DbSet<ContactInquiry> ContactInquiries => Set<ContactInquiry>();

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
            entity.Property(p => p.UserId).HasColumnName("user_id");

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
            entity.ToTable("users");

            entity.HasKey(s => s.StaffId);
            entity.Property(s => s.StaffId)
                  .HasColumnName("user_id")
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

        modelBuilder.Entity<ContactInquiry>(entity =>
        {
            entity.ToTable("contact_inquiries");
            entity.HasKey(x => x.InquiryId);
            entity.Property(x => x.InquiryId).HasColumnName("inquiry_id").ValueGeneratedOnAdd();
            entity.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(120).IsRequired();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(40).IsRequired();
            entity.Property(x => x.Message).HasColumnName("message").IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<RadiologyWorkflow>(entity =>
        {
            entity.ToTable("radiology_workflows");

            entity.HasKey(w => w.WorkflowId);
            entity.Property(w => w.WorkflowId)
                  .HasColumnName("workflow_id")
                  .ValueGeneratedOnAdd();

            entity.Property(w => w.PatientId)
                  .HasColumnName("patient_id");

            // Nullable on purpose: there is no doctors table yet.
            // TODO (Person 3/4): add HasForeignKey("DoctorId") -> doctors(doctor_id) when it exists.
            entity.Property(w => w.DoctorId)
                  .HasColumnName("doctor_id");

            entity.Property(w => w.DoctorName)
                  .HasColumnName("doctor_name")
                  .HasMaxLength(120)
                  .IsRequired();

            entity.Property(w => w.Stage)
                  .HasColumnName("stage")
                  .HasMaxLength(50)
                  .IsRequired();

            entity.Property(w => w.ScanType)
                  .HasColumnName("scan_type")
                  .HasMaxLength(50)
                  .IsRequired();

            entity.Property(w => w.Outcome)
                  .HasColumnName("outcome")
                  .HasMaxLength(200)
                  .IsRequired();

            entity.Property(w => w.Notes)
                  .HasColumnName("notes")
                  .IsRequired();

            entity.Property(w => w.VisitDate)
                  .HasColumnName("visit_date")
                  .IsRequired();

            // Points at staff.staff_id today (the only auth table).
            // TODO (Person 3/4): repoint at users(user_id) when auth moves to a users table.
            entity.Property(w => w.CreatedByUserId)
                  .HasColumnName("created_by_user_id");

            entity.Property(w => w.CreatedAt)
                  .HasColumnName("created_at")
                  .HasDefaultValueSql("NOW()");

            entity.Property(w => w.UpdatedAt)
                  .HasColumnName("updated_at")
                  .HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<DepartmentFile>(entity =>
        {
            entity.ToTable("department_files");

            entity.HasKey(f => f.FileId);
            entity.Property(f => f.FileId)
                  .HasColumnName("file_id")
                  .ValueGeneratedOnAdd();

            entity.Property(f => f.PatientId)
                  .HasColumnName("patient_id")
                  .IsRequired();

            entity.Property(f => f.WorkflowId)
                  .HasColumnName("workflow_id");

            entity.Property(f => f.Category)
                  .HasColumnName("category")
                  .HasMaxLength(30)
                  .IsRequired();

            entity.Property(f => f.OriginalName)
                  .HasColumnName("original_name")
                  .HasMaxLength(255)
                  .IsRequired();

            entity.Property(f => f.FilePath)
                  .HasColumnName("file_path")
                  .HasMaxLength(500)
                  .IsRequired();

            entity.Property(f => f.ContentType)
                  .HasColumnName("content_type")
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(f => f.FileSize)
                  .HasColumnName("file_size")
                  .IsRequired();

            entity.Property(f => f.UploadedByUserId)
                  .HasColumnName("uploaded_by_user_id");

            entity.Property(f => f.UploadedAt)
                  .HasColumnName("uploaded_at")
                  .HasDefaultValueSql("NOW()");
        });
    }
}
