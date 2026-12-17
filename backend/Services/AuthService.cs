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
        var patientId = await _context.Patients.AsNoTracking().Where(p => p.UserId == staff.StaffId).Select(p => (int?)p.PatientId).FirstOrDefaultAsync();
        if (patientId.HasValue) claims.Add(new Claim("patient_id", patientId.Value.ToString()));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        return ToResponse(staff.StaffId, staff.FullName, staff.Email, staff.Role, patientId);
    }

    public async Task<StaffResponseDto?> RegisterAsync(RegisterRequestDto dto, HttpContext httpContext)
    {
        var email = dto.Email!.Trim().ToLowerInvariant();
        if (await _context.Staff.AnyAsync(s => s.Email == email)) return null;
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var user = new RadiologyHis.Api.Models.Staff { Email = email, FullName = dto.FullName!.Trim(), Role = "Patient", PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password) };
        _context.Staff.Add(user);
        await _context.SaveChangesAsync();
        var patient = new RadiologyHis.Api.Models.Patient { UserId = user.StaffId, FullName = user.FullName, DateOfBirth = dto.DateOfBirth, ContactInfo = dto.ContactInfo!.Trim() };
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.StaffId.ToString()), new(ClaimTypes.Name, user.FullName), new(ClaimTypes.Email, user.Email), new(ClaimTypes.Role, user.Role), new("patient_id", patient.PatientId.ToString()) };
        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        return ToResponse(user.StaffId, user.FullName, user.Email, user.Role, patient.PatientId);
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
            user.FindFirstValue(ClaimTypes.Role)!,
            int.TryParse(user.FindFirstValue("patient_id"), out var patientId) ? patientId : null);
    }

    private static StaffResponseDto ToResponse(int id, string fullName, string email, string role, int? patientId = null) => new()
    {
        StaffId = id,
        FullName = fullName,
        Email = email,
        Role = role,
        PatientId = patientId
    };
}
