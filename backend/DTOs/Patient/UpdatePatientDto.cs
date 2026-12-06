using Microsoft.AspNetCore.Http;

namespace RadiologyHis.Api.DTOs.Patient;

// multipart/form-data body of PUT /api/patients/{id}.
// Photo is optional: when it is missing the current photo is kept.
public class UpdatePatientDto
{
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string ContactInfo { get; set; } = string.Empty;
    public IFormFile? Photo { get; set; }
}
