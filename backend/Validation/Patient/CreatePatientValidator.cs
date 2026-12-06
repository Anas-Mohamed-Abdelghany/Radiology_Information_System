using RadiologyHis.Api.DTOs.Patient;

namespace RadiologyHis.Api.Validation.Patient;

public static class CreatePatientValidator
{
    private const long MaxPhotoSize = 5 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    public static Dictionary<string, string[]> Validate(CreatePatientDto dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length > 120)
            errors[nameof(dto.FullName)] = new[] { "Full name is required and must be 120 characters or fewer." };

        if (dto.DateOfBirth == default || dto.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
            errors[nameof(dto.DateOfBirth)] = new[] { "Date of birth must be a valid date in the past." };

        if (!ContactInfoRules.IsValid(dto.ContactInfo))
            errors[nameof(dto.ContactInfo)] = new[] { ContactInfoRules.ErrorMessage };

        // Same checks UpdatePatientValidator applies, so both paths reject the same files
        // before anything is written to disk.
        if (dto.Photo is null || dto.Photo.Length == 0)
        {
            errors[nameof(dto.Photo)] = new[] { "A patient photo is required." };
        }
        else if (dto.Photo.Length > MaxPhotoSize)
        {
            errors[nameof(dto.Photo)] = new[] { "Photo must be 5 MB or smaller." };
        }
        else
        {
            var extension = Path.GetExtension(Path.GetFileName(dto.Photo.FileName)).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                errors[nameof(dto.Photo)] = new[] { "Photo must be a JPG, JPEG, PNG, or WEBP image." };
        }

        return errors;
    }
}
