using Microsoft.AspNetCore.Http;

namespace RadiologyHis.Api.DTOs.Patient;

public class CreatePatientDto
{
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string ContactInfo { get; set; } = string.Empty;
    public IFormFile? Photo { get; set; }
}
