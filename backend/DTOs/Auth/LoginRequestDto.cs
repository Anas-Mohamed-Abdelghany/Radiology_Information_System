namespace RadiologyHis.Api.DTOs.Auth;

// JSON the frontend sends to POST /api/auth/login.
// Nullable on purpose: our validator writes the error messages,
// not ASP.NET's automatic model validation.
public class LoginRequestDto
{
    public string? Email { get; set; }
    public string? Password { get; set; }
}