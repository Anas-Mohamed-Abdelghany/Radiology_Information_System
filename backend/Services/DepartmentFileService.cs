using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RadiologyHis.Api.Authorization;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.DTOs.DepartmentFile;
using RadiologyHis.Api.Models;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.Validation.DepartmentFile;

namespace RadiologyHis.Api.Services;

public class DepartmentFileService : IDepartmentFileService
{
    private static readonly HashSet<string> PreviewableContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    private readonly RadiologyDbContext _context;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<DepartmentFileService> _logger;

    public DepartmentFileService(
        RadiologyDbContext context,
        IFileStorageService fileStorage,
        ILogger<DepartmentFileService> logger)
    {
        _context = context;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<DepartmentFileListResultDto> GetFilesByPatientAsync(
        int patientId,
        int currentUserId,
        string currentUserRole,
        int? currentPatientIdClaim = null,
        CancellationToken cancellationToken = default)
    {
        var patientExists = await _context.Patients
            .AsNoTracking()
            .AnyAsync(p => p.PatientId == patientId, cancellationToken);

        if (!patientExists) return DepartmentFileListResultDto.NotFound();

        if (!DepartmentFilePolicies.CanViewPatient(currentUserRole, patientId, currentUserId, currentPatientIdClaim))
        {
            return DepartmentFileListResultDto.Forbidden();
        }

        var files = await _context.DepartmentFiles
            .AsNoTracking()
            .Where(f => f.PatientId == patientId)
            .OrderByDescending(f => f.UploadedAt)
            .ThenByDescending(f => f.FileId)
            .ToListAsync(cancellationToken);

        return DepartmentFileListResultDto.Found(files.Select(MapToResponse).ToList());
    }

    public async Task<DepartmentFileResponseDto?> UploadFileAsync(
        int patientId,
        UploadDepartmentFileDto dto,
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var patientExists = await _context.Patients
            .AsNoTracking()
            .AnyAsync(p => p.PatientId == patientId, cancellationToken);

        if (!patientExists) return null;

        if (dto.WorkflowId.HasValue)
        {
            var workflowBelongsToPatient = await _context.RadiologyWorkflows
                .AsNoTracking()
                .AnyAsync(w => w.WorkflowId == dto.WorkflowId.Value && w.PatientId == patientId, cancellationToken);

            if (!workflowBelongsToPatient)
                throw new InvalidDataException($"Workflow {dto.WorkflowId.Value} was not found for patient {patientId}.");
        }

        var normalizedCategory = DepartmentFileValidator.NormalizeCategory(dto.Category)
            ?? throw new InvalidDataException("Category must be one of: Scan, Report, Referral.");

        var (storedFileName, contentType, fileSize) = await _fileStorage.SaveDepartmentFileAsync(dto.File!, cancellationToken);
        var originalName = DepartmentFileValidator.SanitizeOriginalFileName(dto.File!.FileName);

        var entity = new DepartmentFile
        {
            PatientId = patientId,
            WorkflowId = dto.WorkflowId,
            Category = normalizedCategory,
            OriginalName = originalName,
            FilePath = storedFileName,
            ContentType = contentType,
            FileSize = fileSize,
            UploadedByUserId = currentUserId > 0 ? currentUserId : null,
            UploadedAt = DateTime.UtcNow
        };

        try
        {
            _context.DepartmentFiles.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist metadata for department file upload on patient {PatientId}. Cleaning up stored file.", patientId);
            try
            {
                await _fileStorage.DeleteDepartmentFileAsync(storedFileName);
            }
            catch (Exception cleanupEx)
            {
                _logger.LogError(cleanupEx, "Failed to clean up orphaned department file after DB insert failure.");
            }
            throw;
        }

        return MapToResponse(entity);
    }

    public async Task<DepartmentFileAccessResultDto> GetFileForAccessAsync(
        int fileId,
        int currentUserId,
        string currentUserRole,
        int? currentPatientIdClaim,
        bool isPreview,
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.DepartmentFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.FileId == fileId, cancellationToken);

        if (entity is null) return DepartmentFileAccessResultDto.NotFound();

        if (!DepartmentFilePolicies.CanViewPatient(currentUserRole, entity.PatientId, currentUserId, currentPatientIdClaim))
            return DepartmentFileAccessResultDto.Forbidden();

        if (isPreview && !PreviewableContentTypes.Contains(entity.ContentType))
            return DepartmentFileAccessResultDto.UnsupportedPreview();

        var stream = _fileStorage.OpenDepartmentFileReadStream(entity.FilePath);
        if (stream is null)
        {
            _logger.LogWarning("Metadata exists for department file {FileId}, but the physical file is missing.", fileId);
            return DepartmentFileAccessResultDto.NotFound();
        }

        return DepartmentFileAccessResultDto.Found(new DepartmentFileContentDto
        {
            Content = stream,
            ContentType = string.IsNullOrWhiteSpace(entity.ContentType) ? "application/octet-stream" : entity.ContentType,
            OriginalName = DepartmentFileValidator.SanitizeOriginalFileName(entity.OriginalName)
        });
    }

    public async Task<bool> DeleteFileAsync(int fileId, CancellationToken cancellationToken = default)
    {
        var entity = await _context.DepartmentFiles
            .FirstOrDefaultAsync(f => f.FileId == fileId, cancellationToken);

        if (entity is null) return false;

        var storedPath = entity.FilePath;

        // Transactional deletion on relational providers: if physical file deletion fails,
        // roll back the DB deletion so metadata and disk do not silently diverge.
        if (_context.Database.IsRelational())
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                _context.DepartmentFiles.Remove(entity);
                await _context.SaveChangesAsync(cancellationToken);
                await _fileStorage.DeleteDepartmentFileAsync(storedPath);
                await transaction.CommitAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete department file {FileId}; rolling back database change.", fileId);
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        _context.DepartmentFiles.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        await _fileStorage.DeleteDepartmentFileAsync(storedPath);
        return true;
    }

    private static DepartmentFileResponseDto MapToResponse(DepartmentFile file) => new()
    {
        FileId = file.FileId,
        PatientId = file.PatientId,
        WorkflowId = file.WorkflowId,
        Category = file.Category,
        OriginalName = file.OriginalName,
        FileUrl = $"/api/files/{file.FileId}/preview",
        DownloadUrl = $"/api/files/{file.FileId}/download",
        ContentType = file.ContentType,
        FileSize = file.FileSize,
        UploadedAt = file.UploadedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    };
}
