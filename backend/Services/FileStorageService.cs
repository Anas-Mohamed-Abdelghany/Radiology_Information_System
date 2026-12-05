using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Services;

public class FileStorageService : IFileStorageService
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private readonly string _uploadDirectory;

    public FileStorageService(IWebHostEnvironment environment)
    {
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        _uploadDirectory = Path.Combine(webRoot, "uploads", "patients");
        Directory.CreateDirectory(_uploadDirectory);
    }

    public async Task<string> SavePatientPhotoAsync(IFormFile photo, CancellationToken cancellationToken = default)
    {
        if (photo.Length == 0 || photo.Length > MaxFileSize)
            throw new InvalidDataException("Photo must be between 1 byte and 5 MB.");

        var extension = Path.GetExtension(Path.GetFileName(photo.FileName)).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new InvalidDataException("Photo must be a JPG, JPEG, PNG, or WEBP image.");

        await using var input = photo.OpenReadStream();
        var header = new byte[12];
        var read = await input.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (!HasMatchingImageSignature(header, read, extension))
            throw new InvalidDataException("The uploaded file contents do not match a supported image type.");

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_uploadDirectory, fileName);
        input.Position = 0;
        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            await input.CopyToAsync(output, cancellationToken);

        return $"/uploads/patients/{fileName}";
    }

    public Task DeletePatientPhotoAsync(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath)) return Task.CompletedTask;

        var fileName = Path.GetFileName(photoPath);
        if (string.IsNullOrWhiteSpace(fileName)) return Task.CompletedTask;
        var fullPath = Path.Combine(_uploadDirectory, fileName);
        if (File.Exists(fullPath)) File.Delete(fullPath);
        return Task.CompletedTask;
    }

    private static bool HasMatchingImageSignature(byte[] bytes, int length, string extension)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            ".png" => length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".webp" => length >= 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
