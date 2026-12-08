using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Services;

public class FileStorageService : IFileStorageService
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    // Seeded patients share these avatars, so they must never be deleted.
    private const string SharedSamplePrefix = "sample-";

    private readonly string _uploadDirectory;

    public FileStorageService(IWebHostEnvironment environment)
    {
        // Keep uploaded files outside wwwroot so publishing/replacing the app does not erase them.
        _uploadDirectory = Path.GetFullPath(Environment.GetEnvironmentVariable("PATIENT_PHOTO_PATH")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RadiologyHis", "patient-photos"));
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

        // Fill the signature buffer completely: a single ReadAsync may legally return
        // fewer bytes than requested. Stops early on end of stream.
        var header = new byte[12];
        var read = 0;
        while (read < header.Length)
        {
            var chunk = await input.ReadAsync(header.AsMemory(read, header.Length - read), cancellationToken);
            if (chunk == 0) break;
            read += chunk;
        }

        if (!HasMatchingImageSignature(header, read, extension))
            throw new InvalidDataException("The uploaded file contents do not match a supported image type.");

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_uploadDirectory, fileName);

        // Rewind when the stream allows it. A non-seekable stream cannot be rewound,
        // so the header bytes already read are written back out before copying the rest.
        if (input.CanSeek) input.Position = 0;

        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
        {
            if (!input.CanSeek)
                await output.WriteAsync(header.AsMemory(0, read), cancellationToken);

            await input.CopyToAsync(output, cancellationToken);
        }

        return $"/uploads/patients/{fileName}";
    }

    public Task DeletePatientPhotoAsync(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath)) return Task.CompletedTask;

        var fileName = Path.GetFileName(photoPath);
        if (string.IsNullOrWhiteSpace(fileName)) return Task.CompletedTask;

        // Deleting or replacing one seeded patient's photo must not remove the
        // avatar that the other seeded patients still point at.
        if (fileName.StartsWith(SharedSamplePrefix, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;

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
