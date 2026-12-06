using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    public PatientsController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    // GET /api/patients?page=1&limit=5
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int limit = 5)
    {
        var result = await _patientService.GetPaginatedPatientsAsync(page, limit);
        return Ok(result);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Create([FromForm] CreatePatientDto dto, CancellationToken cancellationToken)
    {
        var errors = CreatePatientValidator.Validate(dto);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            var patient = await _patientService.CreatePatientAsync(dto, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, patient);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET /api/patients/5
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetPatientByIdAsync(id, cancellationToken);
        if (patient is null) return NotFound(new { message = $"Patient {id} was not found." });
        return Ok(patient);
    }

    // PUT /api/patients/5   (multipart/form-data: fullName, dateOfBirth, contactInfo, optional photo)
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Update(int id, [FromForm] UpdatePatientDto dto, CancellationToken cancellationToken)
    {
        var errors = UpdatePatientValidator.Validate(dto);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            var patient = await _patientService.UpdatePatientAsync(id, dto, cancellationToken);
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
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _patientService.DeletePatientAsync(id, cancellationToken);
        if (!deleted) return NotFound(new { message = $"Patient {id} was not found." });
        return Ok(new { deletedId = id });
    }
}
