namespace RadiologyHis.Api.DTOs.Auth;

public class RegisterRequestDto
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public string? ContactInfo { get; set; }
}
