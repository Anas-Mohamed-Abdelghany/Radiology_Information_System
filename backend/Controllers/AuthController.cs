using Microsoft.AspNetCore.Mvc;
using RadiologyHis.Api.DTOs.Auth;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.Validation.Auth;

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