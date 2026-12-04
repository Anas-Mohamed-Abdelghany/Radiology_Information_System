namespace RadiologyHis.Api.DTOs.Patient;

public class PatientResponseDto
{
    public int PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string DateOfBirth { get; set; } = string.Empty; // Formatted YYYY-MM-DD
    public string ContactInfo { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
}
