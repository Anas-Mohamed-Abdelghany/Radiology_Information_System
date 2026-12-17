using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.DTOs.Patient;
using RadiologyHis.Api.Validation.Patient;

namespace RadiologyHis.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;
    private readonly RadiologyDbContext _context;

    public PatientsController(IPatientService patientService, RadiologyDbContext context)
    {
        _patientService = patientService;
        _context = context;
    }

    // GET /api/patients?page=1&limit=5
    [HttpGet]
    [Authorize(Roles = "Doctor,Staff,Admin")]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int limit = 5)
    {
        var result = await _patientService.GetPaginatedPatientsAsync(page, limit);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Staff,Admin")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Create([FromForm] CreatePatientDto dto, CancellationToken cancellationToken)
    {
        var errors = CreatePatientValidator.Validate(dto);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            var patient = await _patientService.CreatePatientAsync(dto, CurrentStaffId(), User.Identity?.Name ?? "", User.FindFirstValue(ClaimTypes.Email) ?? "", cancellationToken);
            return StatusCode(StatusCodes.Status201Created, patient);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET /api/patients/5
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Doctor,Staff,Admin")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetPatientByIdAsync(id, cancellationToken);
        if (patient is null) return NotFound(new { message = $"Patient {id} was not found." });
        return Ok(patient);
    }

    // PUT /api/patients/5   (multipart/form-data: fullName, dateOfBirth, contactInfo, optional photo)
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Staff,Admin")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Update(int id, [FromForm] UpdatePatientDto dto, CancellationToken cancellationToken)
    {
        var errors = UpdatePatientValidator.Validate(dto);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            var patient = await _patientService.UpdatePatientAsync(id, dto, CurrentStaffId(), User.Identity?.Name ?? "", User.FindFirstValue(ClaimTypes.Email) ?? "", cancellationToken);
            if (patient is null) return NotFound(new { message = $"Patient {id} was not found." });
            return Ok(patient);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // DELETE /api/patients/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _patientService.DeletePatientAsync(id, CurrentStaffId(), User.Identity?.Name ?? "", User.FindFirstValue(ClaimTypes.Email) ?? "", cancellationToken);
        if (!deleted) return NotFound(new { message = $"Patient {id} was not found." });
        return Ok(new { deletedId = id });
    }

    [HttpGet("{id:int}/audit")]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> GetAudit(int id, CancellationToken cancellationToken)
    {
        var rows = await _context.PatientAuditTrail.AsNoTracking().Where(a => a.PatientId == id)
            .OrderByDescending(a => a.OccurredAt).ToListAsync(cancellationToken);
        return Ok(rows);
    }

    // GET /api/patients/5/profile -> 200 profile | 403 another patient's profile | 404 no patient
    [HttpGet("{id:int}/profile")]
    [Authorize(Roles = "Patient,Doctor,Staff,Admin")]
    public async Task<IActionResult> GetProfile(int id, CancellationToken cancellationToken)
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        if (role == "Patient")
        {
            var ownPatientId = await _context.Patients.AsNoTracking().Where(p => p.UserId == CurrentStaffId()).Select(p => (int?)p.PatientId).FirstOrDefaultAsync(cancellationToken);
            if (ownPatientId != id) return Forbid();
        }
        var result = await _patientService.GetPatientProfileAsync(id, CurrentStaffId(), role, cancellationToken);

        if (result.IsForbidden)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You are not allowed to open this patient profile." });

        if (result.Profile is null)
            return NotFound(new { message = $"Patient {id} was not found." });

        return Ok(result.Profile);
    }

    private int CurrentStaffId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
