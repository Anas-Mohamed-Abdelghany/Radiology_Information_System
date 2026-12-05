using Microsoft.AspNetCore.Http;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IFileStorageService
{
    Task<string> SavePatientPhotoAsync(IFormFile photo, CancellationToken cancellationToken = default);
    Task DeletePatientPhotoAsync(string? photoPath);
}
