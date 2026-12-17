using RadiologyHis.Api.DTOs.DepartmentFile;
using RadiologyHis.Api.Services;

namespace RadiologyHis.Api.Validation.DepartmentFile;

public static class DepartmentFileValidator
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly Dictionary<string, string> CategoryMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Scan"] = "Scan",
        ["Report"] = "Report",
        ["Referral"] = "Referral"
    };

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png", ".webp"
    };

    public static string? NormalizeCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category)) return null;
        return CategoryMap.TryGetValue(category.Trim(), out var normalized) ? normalized : null;
    }

    public static string SanitizeOriginalFileName(string? rawFileName)
    {
        var baseName = Path.GetFileName(rawFileName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(baseName)) return "document";

        var cleaned = new string(baseName.Where(ch => !char.IsControl(ch)).ToArray());
        if (string.IsNullOrWhiteSpace(cleaned)) return "document";

        return cleaned.Length > 255 ? cleaned[..255] : cleaned;
    }

    public static async Task<Dictionary<string, string[]>> ValidateAsync(
        UploadDepartmentFileDto dto,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();

        if (NormalizeCategory(dto.Category) is null)
        {
            errors["category"] = new[] { "Category must be one of: Scan, Report, Referral." };
        }

        if (dto.WorkflowId is <= 0)
        {
            errors["workflowId"] = new[] { "WorkflowId must be a positive integer when provided." };
        }

        if (dto.File is null || dto.File.Length == 0)
        {
            errors["file"] = new[] { "A non-empty file is required." };
            return errors;
        }

        if (dto.File.Length > MaxFileSizeBytes)
        {
            errors["file"] = new[] { "File size must be 10 MB or smaller." };
            return errors;
        }

        var safeName = SanitizeOriginalFileName(dto.File.FileName);
        var extension = Path.GetExtension(safeName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            errors["file"] = new[] { "File must be a PDF, JPG, JPEG, PNG, or WEBP." };
            return errors;
        }

        var validSignature = await FileStorageService.HasValidDepartmentFileSignatureAsync(dto.File, extension, cancellationToken);
        if (!validSignature)
        {
            errors["file"] = new[] { "The uploaded file contents do not match the declared file type." };
        }

        return errors;
    }
}
