using System.Security.Claims;
using RadiologyHis.Api.DTOs.Auth;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IAuthService
{
    // Returns the staff on success, or null when email/password is wrong.
    // On success it also creates the login cookie (the session).
    Task<StaffResponseDto?> LoginAsync(LoginRequestDto dto, HttpContext httpContext);
    Task<StaffResponseDto?> RegisterAsync(RegisterRequestDto dto, HttpContext httpContext);

    // Deletes the login cookie (ends the session).
    Task LogoutAsync(HttpContext httpContext);

    // Who is logged in right now? null when nobody is.
    StaffResponseDto? GetCurrentStaff(ClaimsPrincipal user);
}
