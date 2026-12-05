using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.DTOs.Auth;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Services;

// Login / logout logic:
//  1. find the staff row by email
//  2. compare the typed password with the stored bcrypt hash
//  3. on success, create the login cookie (= the session)
public class AuthService : IAuthService
{
    private readonly RadiologyDbContext _context;

    public AuthService(RadiologyDbContext context)
    {
        _context = context;
    }

    public async Task<StaffResponseDto?> LoginAsync(LoginRequestDto dto, HttpContext httpContext)
    {
        var email = dto.Email!.Trim().ToLowerInvariant();   // emails are stored lowercase

        // EF Core sends this as a parameterized query (safe from SQL injection).
        var staff = await _context.Staff
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Email == email);

        // Same answer for "unknown email" and "wrong password" on purpose,
        // so an attacker can't tell which emails exist.
        if (staff is null || !BCrypt.Net.BCrypt.Verify(dto.Password, staff.PasswordHash))
            return null;

        // Claims = facts about the user stored inside the cookie.
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, staff.StaffId.ToString()),
            new(ClaimTypes.Name, staff.FullName),
            new(ClaimTypes.Email, staff.Email),
            new(ClaimTypes.Role, staff.Role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return ToResponse(staff.StaffId, staff.FullName, staff.Email, staff.Role);
    }

    public Task LogoutAsync(HttpContext httpContext) =>
        httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    public StaffResponseDto? GetCurrentStaff(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true) return null;

        return ToResponse(
            int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
            user.FindFirstValue(ClaimTypes.Name)!,
            user.FindFirstValue(ClaimTypes.Email)!,
            user.FindFirstValue(ClaimTypes.Role)!);
    }

    private static StaffResponseDto ToResponse(int id, string fullName, string email, string role) => new()
    {
        StaffId = id,
        FullName = fullName,
        Email = email,
        Role = role
    };
}
