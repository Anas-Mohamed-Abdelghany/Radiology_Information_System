using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RadiologyHis.Api.DTOs.Workflow;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.Validation.Workflow;

namespace RadiologyHis.Api.Controllers;

// Radiology workflow endpoints (Phase 2 — Person 2).
//   POST /api/patients/{patientId}/workflows -> 201 | 400 validation | 403 "Patient" role | 404 no patient
//   PUT  /api/workflows/{workflowId}         -> 200 | 400 validation | 403 "Patient" role | 404 no workflow
// Everything else (any staff/doctor/admin role) is allowed to add and edit stages.
[ApiController]
[Route("api")]
[Authorize(Roles = "Doctor,Staff,Admin")]
public class WorkflowsController : ControllerBase
{
    private readonly IWorkflowService _workflowService;

    public WorkflowsController(IWorkflowService workflowService)
    {
        _workflowService = workflowService;
    }

    [HttpPost("patients/{patientId:int}/workflows")]
    public async Task<IActionResult> Add(int patientId, [FromBody] CreateWorkflowDto dto, CancellationToken cancellationToken)
    {
        // Deny before validating: a patient-session must never learn about validation.
        if (IsPatientRole()) return Forbidden();

        var errors = WorkflowValidator.Validate(dto);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));

        var created = await _workflowService.AddWorkflowAsync(patientId, dto, CurrentUserId(), cancellationToken);
        if (created is null) return NotFound(new { message = $"Patient {patientId} was not found." });

        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("workflows/{workflowId:int}")]
    public async Task<IActionResult> Update(int workflowId, [FromBody] UpdateWorkflowDto dto, CancellationToken cancellationToken)
    {
        if (IsPatientRole()) return Forbidden();

        var errors = WorkflowValidator.Validate(dto);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));

        var updated = await _workflowService.UpdateWorkflowAsync(workflowId, dto, cancellationToken);
        if (updated is null) return NotFound(new { message = $"Workflow {workflowId} was not found." });

        return Ok(updated);
    }

    // The cookie carries the staff role in ClaimTypes.Role (see AuthService).
    private bool IsPatientRole() =>
        string.Equals(User.FindFirstValue(ClaimTypes.Role), "Patient", StringComparison.OrdinalIgnoreCase);

    private IActionResult Forbidden() =>
        StatusCode(StatusCodes.Status403Forbidden,
            new { message = "Patients cannot change radiology workflows." });

    private int CurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}
