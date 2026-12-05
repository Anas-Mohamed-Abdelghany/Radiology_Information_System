using RadiologyHis.Api.DTOs.Patient;

namespace RadiologyHis.Api.Validation.Patient;

public static class CreatePatientValidator
{
    public static Dictionary<string, string[]> Validate(CreatePatientDto dto)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length > 120)
            errors[nameof(dto.FullName)] = new[] { "Full name is required and must be 120 characters or fewer." };
        if (dto.DateOfBirth == default || dto.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow))
            errors[nameof(dto.DateOfBirth)] = new[] { "Date of birth must be a valid date in the past." };
        if (string.IsNullOrWhiteSpace(dto.ContactInfo) || dto.ContactInfo.Trim().Length > 150)
            errors[nameof(dto.ContactInfo)] = new[] { "Contact information is required and must be 150 characters or fewer." };
        if (dto.Photo is null || dto.Photo.Length == 0)
            errors[nameof(dto.Photo)] = new[] { "A patient photo is required." };
        else if (dto.Photo.Length > 5 * 1024 * 1024)
            errors[nameof(dto.Photo)] = new[] { "Photo must be 5 MB or smaller." };

        return errors;
    }
}
