using RadiologyHis.Api.DTOs.DepartmentFile;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IDepartmentFileService
{
    Task<DepartmentFileListResultDto> GetFilesByPatientAsync(
        int patientId,
        int currentUserId,
        string currentUserRole,
        int? currentPatientIdClaim = null,
        CancellationToken cancellationToken = default);

    Task<DepartmentFileResponseDto?> UploadFileAsync(
        int patientId,
        UploadDepartmentFileDto dto,
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<DepartmentFileAccessResultDto> GetFileForAccessAsync(
        int fileId,
        int currentUserId,
        string currentUserRole,
        int? currentPatientIdClaim,
        bool isPreview,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteFileAsync(int fileId, CancellationToken cancellationToken = default);
}
