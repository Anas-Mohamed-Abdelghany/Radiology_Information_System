using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.DTOs.Patient;
using RadiologyHis.Api.DTOs.Workflow;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.Models;

namespace RadiologyHis.Api.Services;

public class PatientService : IPatientService
{
    private readonly RadiologyDbContext _context;
    private readonly IFileStorageService _fileStorage;

    public PatientService(RadiologyDbContext context, IFileStorageService fileStorage)
    {
        _context = context;
        _fileStorage = fileStorage;
    }

    public async Task<PaginatedPatientsDto> GetPaginatedPatientsAsync(int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 5;
        if (pageSize > 50) pageSize = 50;

        var totalCount = await _context.Patients.CountAsync();
        var totalPages = totalCount == 0
            ? 1
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        if (page > totalPages) page = totalPages;

        // Newest first: a patient registered a moment ago must be visible on page 1,
        // not on the last page of the list.
        // Project only the columns we need; DateOnly is formatted in memory because
        // ToString("yyyy-MM-dd") is not translated to SQL by Npgsql.
        var rows = await _context.Patients
            .AsNoTracking()
            .OrderByDescending(p => p.PatientId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.PatientId,
                p.FullName,
                p.DateOfBirth,
                p.ContactInfo,
                p.PhotoPath
            })
            .ToListAsync();

        var items = rows
            .Select(p => new PatientResponseDto
            {
                PatientId = p.PatientId,
                FullName = p.FullName,
                DateOfBirth = p.DateOfBirth.ToString("yyyy-MM-dd"),
                ContactInfo = p.ContactInfo,
                PhotoUrl = p.PhotoPath
            })
            .ToList();

        return new PaginatedPatientsDto
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    public async Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, int staffId, string staffName, string staffEmail, CancellationToken cancellationToken = default)
    {
        if (dto.Photo is null) throw new InvalidDataException("A patient photo is required.");
        var photoPath = await _fileStorage.SavePatientPhotoAsync(dto.Photo, cancellationToken);
        try
        {
            var patient = new Patient
            {
                FullName = dto.FullName.Trim(),
                DateOfBirth = dto.DateOfBirth,
                ContactInfo = dto.ContactInfo.Trim(),
                PhotoPath = photoPath
            };
            _context.Patients.Add(patient);
            await _context.SaveChangesAsync(cancellationToken);
            AddAudit(patient.PatientId, "Created", staffId, staffName, staffEmail);
            await _context.SaveChangesAsync(cancellationToken);

            return new PatientResponseDto
            {
                PatientId = patient.PatientId,
                FullName = patient.FullName,
                DateOfBirth = patient.DateOfBirth.ToString("yyyy-MM-dd"),
                ContactInfo = patient.ContactInfo,
                PhotoUrl = patient.PhotoPath
            };
        }
        catch
        {
            await _fileStorage.DeletePatientPhotoAsync(photoPath);
            throw;
        }
    }

    public async Task<PatientResponseDto?> GetPatientByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PatientId == id, cancellationToken);

        return patient is null ? null : MapToResponse(patient);
    }

    public async Task<PatientResponseDto?> UpdatePatientAsync(int id, UpdatePatientDto dto, int staffId, string staffName, string staffEmail, CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientId == id, cancellationToken);
        if (patient is null) return null;

        var oldPhotoPath = patient.PhotoPath;
        string? newPhotoPath = null;

        // Save the new file first; the old one is only removed after the database update succeeds.
        if (dto.Photo is not null)
            newPhotoPath = await _fileStorage.SavePatientPhotoAsync(dto.Photo, cancellationToken);

        try
        {
            patient.FullName = dto.FullName.Trim();
            patient.DateOfBirth = dto.DateOfBirth;
            patient.ContactInfo = dto.ContactInfo.Trim();
            patient.UpdatedAt = DateTime.UtcNow;
            if (newPhotoPath is not null) patient.PhotoPath = newPhotoPath;

            await _context.SaveChangesAsync(cancellationToken);
            AddAudit(patient.PatientId, "Updated", staffId, staffName, staffEmail);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Database update failed: remove the file we just saved so no orphan is left on disk.
            if (newPhotoPath is not null) await _fileStorage.DeletePatientPhotoAsync(newPhotoPath);
            throw;
        }

        // Replaced photo: delete the previous file from disk.
        // Seeded patients share the sample-*.png avatars, and FileStorageService
        // refuses to delete those, so replacing one never breaks the others.
        if (newPhotoPath is not null && !string.IsNullOrWhiteSpace(oldPhotoPath))
            await _fileStorage.DeletePatientPhotoAsync(oldPhotoPath);

        return MapToResponse(patient);
    }

    private static PatientResponseDto MapToResponse(Patient patient) => new()
    {
        PatientId = patient.PatientId,
        FullName = patient.FullName,
        DateOfBirth = patient.DateOfBirth.ToString("yyyy-MM-dd"),
        ContactInfo = patient.ContactInfo,
        PhotoUrl = patient.PhotoPath
    };

    public async Task<bool> DeletePatientAsync(int id, int staffId, string staffName, string staffEmail, CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientId == id, cancellationToken);
        if (patient is null) return false;

        var photoPath = patient.PhotoPath;

        // Delete the DB row first; if this fails the photo must stay.
        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync(cancellationToken);
        AddAudit(patient.PatientId, "Deleted", staffId, staffName, staffEmail);
        await _context.SaveChangesAsync(cancellationToken);

        // Row is gone. A leftover file is harmless, so a file error must not turn this into a 500.
        // Shared seeded avatars (sample-*.png) are never deleted.
        try { await _fileStorage.DeletePatientPhotoAsync(photoPath); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        return true;
    }

    private void AddAudit(int patientId, string action, int staffId, string staffName, string staffEmail) =>
        _context.PatientAuditTrail.Add(new PatientAuditEntry
        {
            PatientId = patientId,
            Action = action,
            StaffId = staffId,
            StaffName = staffName,
            StaffEmail = staffEmail,
            OccurredAt = DateTime.UtcNow,
        });

    // Person 2 (Phase 2): everything the profile page shows in one call.
    public async Task<PatientProfileResultDto> GetPatientProfileAsync(int patientId, int currentUserId, string currentUserRole, CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PatientId == patientId, cancellationToken);

        if (patient is null) return PatientProfileResultDto.NotFound();

        // Only "Patient"-role sessions are restricted, and only to their own record.
        // TODO (Person 3/4): patients has no owner column yet, so a patient-portal
        // account is matched by id (the auth row id equals the patient id). Replace
        // this with the real owner/user column once the portal users table exists.
        if (string.Equals(currentUserRole, "Patient", StringComparison.OrdinalIgnoreCase)
            && patient.PatientId != currentUserId)
        {
            return PatientProfileResultDto.Forbidden();
        }

        var workflows = await _context.RadiologyWorkflows
            .AsNoTracking()
            .Where(w => w.PatientId == patientId)
            .OrderByDescending(w => w.VisitDate)
            .ThenByDescending(w => w.WorkflowId)
            .ToListAsync(cancellationToken);

        var workflowDtos = workflows.Select(MapWorkflow).ToList();

        var files = await _context.DepartmentFiles
            .AsNoTracking()
            .Where(f => f.PatientId == patientId)
            .OrderByDescending(f => f.UploadedAt)
            .ThenByDescending(f => f.FileId)
            .ToListAsync(cancellationToken);

        // Combined activity history, newest first.
        var timeline = workflowDtos.Select(w => new PatientTimelineItemDto
        {
            ItemType = "Workflow",
            ReferenceId = w.WorkflowId,
            Date = w.VisitDate,
            Title = w.Stage,
            Subtitle = w.ScanType,
            Details = string.Join(" · ", new[] { w.DoctorName, w.Outcome, w.Notes }
                .Where(s => !string.IsNullOrWhiteSpace(s)))
        })
        .Concat(files.Select(f => new PatientTimelineItemDto
        {
            ItemType = "File",
            ReferenceId = f.FileId,
            Date = f.UploadedAt.ToUniversalTime().ToString("yyyy-MM-dd"),
            Title = f.Category,
            Subtitle = f.OriginalName,
            Details = $"Uploaded {f.ContentType}"
        }))
        .OrderByDescending(item => item.Date, StringComparer.Ordinal)
        .ThenByDescending(item => item.ReferenceId)
        .ToList();

        return PatientProfileResultDto.Found(new PatientProfileDto
        {
            Patient = MapToResponse(patient),
            Workflows = workflowDtos,
            Timeline = timeline
        });
    }

    private static WorkflowResponseDto MapWorkflow(RadiologyWorkflow workflow) => new()
    {
        WorkflowId = workflow.WorkflowId,
        PatientId = workflow.PatientId,
        DoctorId = workflow.DoctorId,
        DoctorName = workflow.DoctorName,
        Stage = workflow.Stage,
        ScanType = workflow.ScanType,
        Outcome = workflow.Outcome,
        Notes = workflow.Notes,
        VisitDate = workflow.VisitDate.ToString("yyyy-MM-dd"),
        CreatedAt = workflow.CreatedAt,
        UpdatedAt = workflow.UpdatedAt
    };
}
