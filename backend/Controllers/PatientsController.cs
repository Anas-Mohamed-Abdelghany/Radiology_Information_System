using Microsoft.AspNetCore.Mvc;
using RadiologyHis.Api.Services.Interfaces;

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

    // TODO (Member 3): [HttpPost] Create
    // TODO (Member 4): [HttpGet("{id}")] GetById & [HttpPut("{id}")] Update
    // TODO (Member 5): [HttpDelete("{id}")] Delete
}
