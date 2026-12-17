using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Services;

public class FileStorageService : IFileStorageService
{
    private const long MaxPhotoFileSize = 5 * 1024 * 1024;
    private const long MaxDepartmentFileSize = 10 * 1024 * 1024;

    // Seeded patients and sample department files share these assets, so they must never be deleted.
    private const string SharedSamplePrefix = "sample-";

    private readonly string _uploadDirectory;
    private readonly string _departmentUploadDirectory;
    private readonly string _departmentSampleDirectory;

    public FileStorageService(IWebHostEnvironment environment, IConfiguration? configuration = null)
    {
        // Keep uploaded files outside wwwroot so publishing/replacing the app does not erase them
        // and medical documents are never exposed through unrestricted static file serving.
        var photoPath = configuration?["PATIENT_PHOTO_PATH"]
            ?? Environment.GetEnvironmentVariable("PATIENT_PHOTO_PATH")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RadiologyHis", "patient-photos");
        _uploadDirectory = Path.GetFullPath(photoPath);
        Directory.CreateDirectory(_uploadDirectory);

        var deptPath = configuration?["DEPARTMENT_FILES_PATH"]
            ?? Environment.GetEnvironmentVariable("DEPARTMENT_FILES_PATH")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RadiologyHis", "department-files");
        _departmentUploadDirectory = Path.GetFullPath(deptPath);
        Directory.CreateDirectory(_departmentUploadDirectory);

        _departmentSampleDirectory = Path.GetFullPath(
            Path.Combine(environment.ContentRootPath, "App_Data", "department-files"));
    }

    public async Task<string> SavePatientPhotoAsync(IFormFile photo, CancellationToken cancellationToken = default)
    {
        if (photo.Length == 0 || photo.Length > MaxPhotoFileSize)
            throw new InvalidDataException("Photo must be between 1 byte and 5 MB.");

        var extension = Path.GetExtension(Path.GetFileName(photo.FileName)).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new InvalidDataException("Photo must be a JPG, JPEG, PNG, or WEBP image.");

        var fileName = await SaveValidatedFileAsync(photo, extension, _uploadDirectory, allowPdf: false, cancellationToken);
        return $"/uploads/patients/{fileName}";
    }

    public Task DeletePatientPhotoAsync(string? photoPath) =>
        DeleteFileFromDirectoryAsync(photoPath, _uploadDirectory);

    public async Task<(string StoredFileName, string ContentType, long FileSize)> SaveDepartmentFileAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file.Length == 0 || file.Length > MaxDepartmentFileSize)
            throw new InvalidDataException("Department file must be between 1 byte and 10 MB.");

        var extension = Path.GetExtension(Path.GetFileName(file.FileName)).ToLowerInvariant();
        if (extension is not (".pdf" or ".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new InvalidDataException("Department file must be a PDF, JPG, JPEG, PNG, or WEBP.");

        var fileName = await SaveValidatedFileAsync(file, extension, _departmentUploadDirectory, allowPdf: true, cancellationToken);
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        return (fileName, contentType, file.Length);
    }

    public Task DeleteDepartmentFileAsync(string? storedFilePath) =>
        DeleteFileFromDirectoryAsync(storedFilePath, _departmentUploadDirectory);

    public Stream? OpenDepartmentFileReadStream(string? storedFilePath)
    {
        var fileName = ExtractSafeFileName(storedFilePath);
        if (fileName is null) return null;

        var primaryPath = ResolveSafePath(_departmentUploadDirectory, fileName);
        if (primaryPath is not null && File.Exists(primaryPath))
            return new FileStream(primaryPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);

        // Seeded sample files live in App_Data/department-files outside wwwroot.
        if (fileName.StartsWith(SharedSamplePrefix, StringComparison.OrdinalIgnoreCase))
        {
            var samplePath = ResolveSafePath(_departmentSampleDirectory, fileName);
            if (samplePath is not null && File.Exists(samplePath))
                return new FileStream(samplePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        }

        return null;
    }

    public static async Task<bool> HasValidDepartmentFileSignatureAsync(
        IFormFile file,
        string extension,
        CancellationToken cancellationToken = default)
    {
        await using var input = file.OpenReadStream();
        var (header, read) = await ReadHeaderAsync(input, cancellationToken);
        return extension == ".pdf"
            ? HasPdfSignature(header, read)
            : HasMatchingImageSignature(header, read, extension);
    }

    private static async Task<string> SaveValidatedFileAsync(
        IFormFile file,
        string extension,
        string targetDirectory,
        bool allowPdf,
        CancellationToken cancellationToken)
    {
        await using var input = file.OpenReadStream();
        var (header, read) = await ReadHeaderAsync(input, cancellationToken);

        var validSignature = allowPdf && extension == ".pdf"
            ? HasPdfSignature(header, read)
            : HasMatchingImageSignature(header, read, extension);

        if (!validSignature)
            throw new InvalidDataException("The uploaded file contents do not match the declared file type.");

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = ResolveSafePath(targetDirectory, fileName)
            ?? throw new InvalidDataException("Invalid storage path.");

        // Rewind when the stream allows it. A non-seekable stream cannot be rewound,
        // so the header bytes already read are written back out before copying the rest.
        if (input.CanSeek) input.Position = 0;

        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
        {
            if (!input.CanSeek)
                await output.WriteAsync(header.AsMemory(0, read), cancellationToken);

            await input.CopyToAsync(output, cancellationToken);
        }

        return fileName;
    }

    private static async Task<(byte[] Header, int Read)> ReadHeaderAsync(Stream input, CancellationToken cancellationToken)
    {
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
        return (header, read);
    }

    private static Task DeleteFileFromDirectoryAsync(string? relativePath, string targetDirectory)
    {
        var fileName = ExtractSafeFileName(relativePath);
        if (fileName is null) return Task.CompletedTask;

        // Deleting or replacing one seeded record must not remove shared sample assets.
        if (fileName.StartsWith(SharedSamplePrefix, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;

        var fullPath = ResolveSafePath(targetDirectory, fileName);
        if (fullPath is not null && File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }

    private static string? ExtractSafeFileName(string? storedFilePath)
    {
        if (string.IsNullOrWhiteSpace(storedFilePath)) return null;
        var fileName = Path.GetFileName(storedFilePath.Trim());
        if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or "..") return null;
        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
        return fileName;
    }

    private static string? ResolveSafePath(string baseDirectory, string fileName)
    {
        var normalizedBase = Path.GetFullPath(baseDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        var candidate = Path.GetFullPath(Path.Combine(normalizedBase, fileName));
        return candidate.StartsWith(normalizedBase, StringComparison.OrdinalIgnoreCase)
            ? candidate
            : null;
    }

    private static bool HasPdfSignature(byte[] bytes, int length) =>
        length >= 4 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46; // %PDF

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
