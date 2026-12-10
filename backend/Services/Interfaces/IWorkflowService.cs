using RadiologyHis.Api.DTOs.Workflow;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IWorkflowService
{
    // Returns null when the patient does not exist (controller answers 404).
    Task<WorkflowResponseDto?> AddWorkflowAsync(int patientId, CreateWorkflowDto dto, int performedByUserId, CancellationToken ct = default);

    // Returns null when the workflow does not exist (controller answers 404).
    Task<WorkflowResponseDto?> UpdateWorkflowAsync(int workflowId, UpdateWorkflowDto dto, CancellationToken ct = default);
}
