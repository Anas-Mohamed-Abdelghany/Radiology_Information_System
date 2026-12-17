using Microsoft.AspNetCore.Mvc;
using RadiologyHis.Api.DTOs.Auth;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.Validation.Auth;
using System.Net.Mail;

namespace RadiologyHis.Api.Controllers;

// HTTP only: validate -> call service -> return a status code.
//   POST /api/auth/login   -> 200 staff | 400 field errors | 401 wrong credentials
//   POST /api/auth/logout  -> 200 { message: "Logged out" }
//   GET  /api/auth/me      -> 200 staff | 401 not logged in
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        var errors = LoginRequestValidator.Validate(dto);
        if (errors.Count > 0)
            return BadRequest(new { message = "Validation failed.", errors });

        var staff = await _authService.LoginAsync(dto, HttpContext);
        if (staff is null)
            return Unauthorized(new { message = "Invalid email or password." });

        return Ok(staff);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length > 120) errors["fullName"] = new[] { "Enter your full name (up to 120 characters)." };
        if (string.IsNullOrWhiteSpace(dto.Email) || !MailAddress.TryCreate(dto.Email.Trim(), out _)) errors["email"] = new[] { "Enter a valid email address." };
        if (string.IsNullOrEmpty(dto.Password) || dto.Password.Length < 8 || dto.Password.Length > 100) errors["password"] = new[] { "Password must be between 8 and 100 characters." };
        if (dto.DateOfBirth == default || dto.DateOfBirth >= DateOnly.FromDateTime(DateTime.UtcNow)) errors["dateOfBirth"] = new[] { "Date of birth must be in the past." };
        if (string.IsNullOrWhiteSpace(dto.ContactInfo) || dto.ContactInfo.Trim().Length > 150) errors["contactInfo"] = new[] { "Enter contact information (up to 150 characters)." };
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));
        var user = await _authService.RegisterAsync(dto, HttpContext);
        if (user is null) return Conflict(new { message = "An account with this email already exists." });
        return StatusCode(StatusCodes.Status201Created, user);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _authService.LogoutAsync(HttpContext);
        return Ok(new { message = "Logged out" });
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        var staff = _authService.GetCurrentStaff(User);
        return staff is null ? Unauthorized() : Ok(staff);
    }
}
