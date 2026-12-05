using Microsoft.AspNetCore.Mvc;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.DTOs.Patient;
using RadiologyHis.Api.Validation.Patient;

namespace RadiologyHis.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
// TODO (Member 1): Uncomment [Authorize] once AuthController & Cookie Auth are implemented
// [Authorize]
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

    // TODO (Member 4): [HttpGet("{id}")] GetById & [HttpPut("{id}")] Update
    // TODO (Member 5): [HttpDelete("{id}")] Delete
}
