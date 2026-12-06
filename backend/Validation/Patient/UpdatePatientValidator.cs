using RadiologyHis.Api.DTOs.Patient;

namespace RadiologyHis.Api.Validation.Patient;

public static class UpdatePatientValidator
{
    private const long MaxPhotoSize = 5 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    public static Dictionary<string, string[]> Validate(UpdatePatientDto dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length > 120)
            errors[nameof(dto.FullName)] = new[] { "Full name is required and must be 120 characters or fewer." };

        if (dto.DateOfBirth == default || dto.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
            errors[nameof(dto.DateOfBirth)] = new[] { "Date of birth must be a valid date in the past." };

        if (string.IsNullOrWhiteSpace(dto.ContactInfo) || dto.ContactInfo.Trim().Length > 150)
            errors[nameof(dto.ContactInfo)] = new[] { "Contact information is required and must be 150 characters or fewer." };

        // The photo is optional on edit, but if one is sent it must be a valid image.
        if (dto.Photo is not null)
        {
            var extension = Path.GetExtension(Path.GetFileName(dto.Photo.FileName)).ToLowerInvariant();
            if (dto.Photo.Length == 0)
                errors[nameof(dto.Photo)] = new[] { "The selected photo is empty." };
            else if (dto.Photo.Length > MaxPhotoSize)
                errors[nameof(dto.Photo)] = new[] { "Photo must be 5 MB or smaller." };
            else if (!AllowedExtensions.Contains(extension))
                errors[nameof(dto.Photo)] = new[] { "Photo must be a JPG, JPEG, PNG, or WEBP image." };
        }

        return errors;
    }
}
