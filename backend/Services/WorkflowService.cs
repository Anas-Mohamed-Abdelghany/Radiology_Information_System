using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.DTOs.Workflow;
using RadiologyHis.Api.Models;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Services;

public class WorkflowService : IWorkflowService
{
    private readonly RadiologyDbContext _context;

    public WorkflowService(RadiologyDbContext context)
    {
        _context = context;
    }

    public async Task<WorkflowResponseDto?> AddWorkflowAsync(int patientId, CreateWorkflowDto dto, int performedByUserId, CancellationToken ct = default)
    {
        // The FK would answer this too, but we want a clean 404 instead of a 500.
        var patientExists = await _context.Patients.AsNoTracking()
            .AnyAsync(p => p.PatientId == patientId, ct);
        if (!patientExists) return null;

        var workflow = new RadiologyWorkflow
        {
            PatientId = patientId,
            // TODO (Person 3/4): validate against the doctors table once it exists.
            DoctorId = dto.DoctorId,
            DoctorName = (dto.DoctorName ?? string.Empty).Trim(),
            Stage = (dto.Stage ?? string.Empty).Trim(),
            ScanType = (dto.ScanType ?? string.Empty).Trim(),
            Outcome = (dto.Outcome ?? string.Empty).Trim(),
            Notes = (dto.Notes ?? string.Empty).Trim(),
            VisitDate = dto.VisitDate,
            CreatedByUserId = performedByUserId
            // CreatedAt / UpdatedAt are left unset so the NOW() column defaults apply.
        };

        _context.RadiologyWorkflows.Add(workflow);
        await _context.SaveChangesAsync(ct);

        return Map(workflow);
    }

    public async Task<WorkflowResponseDto?> UpdateWorkflowAsync(int workflowId, UpdateWorkflowDto dto, CancellationToken ct = default)
    {
        var workflow = await _context.RadiologyWorkflows
            .FirstOrDefaultAsync(w => w.WorkflowId == workflowId, ct);
        if (workflow is null) return null;

        workflow.DoctorId = dto.DoctorId;
        workflow.DoctorName = (dto.DoctorName ?? string.Empty).Trim();
        workflow.Stage = (dto.Stage ?? string.Empty).Trim();
        workflow.ScanType = (dto.ScanType ?? string.Empty).Trim();
        workflow.Outcome = (dto.Outcome ?? string.Empty).Trim();
        workflow.Notes = (dto.Notes ?? string.Empty).Trim();
        workflow.VisitDate = dto.VisitDate;
        workflow.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(ct);

        return Map(workflow);
    }

    private static WorkflowResponseDto Map(RadiologyWorkflow workflow) => new()
    {
        WorkflowId = workflow.WorkflowId,
        PatientId = workflow.PatientId,
        DoctorId = workflow.DoctorId,
        DoctorName = workflow.DoctorName,
        Stage = workflow.Stage,
        ScanType = workflow.ScanType,
        Outcome = workflow.Outcome,
        Notes = workflow.Notes,
        VisitDate = workflow.VisitDate.ToString("yyyy-MM-dd"),
        CreatedAt = workflow.CreatedAt,
        UpdatedAt = workflow.UpdatedAt
    };
}
