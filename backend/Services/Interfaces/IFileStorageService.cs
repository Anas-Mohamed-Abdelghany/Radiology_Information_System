using Microsoft.AspNetCore.Http;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IFileStorageService
{
    Task<string> SavePatientPhotoAsync(IFormFile photo, CancellationToken cancellationToken = default);
    Task DeletePatientPhotoAsync(string? photoPath);
    Task<(string StoredFileName, string ContentType, long FileSize)> SaveDepartmentFileAsync(IFormFile file, CancellationToken cancellationToken = default);
    Task DeleteDepartmentFileAsync(string? storedFilePath);
    Stream? OpenDepartmentFileReadStream(string? storedFilePath);
}
