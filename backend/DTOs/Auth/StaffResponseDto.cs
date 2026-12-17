namespace RadiologyHis.Api.DTOs.Auth;

// What the API returns about the logged-in staff member.
// Deliberately has NO password hash.
public class StaffResponseDto
{
    public int StaffId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? PatientId { get; set; }
}
