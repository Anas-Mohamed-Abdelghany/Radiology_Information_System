using RadiologyHis.Api.DTOs.Workflow;

namespace RadiologyHis.Api.DTOs.Patient;

// GET /api/patients/{id}/profile payload: the patient card, the ordered
// radiology workflows and one merged timeline sorted newest first.
public class PatientProfileDto
{
    public PatientResponseDto Patient { get; set; } = new();
    public List<WorkflowResponseDto> Workflows { get; set; } = new();
    public List<PatientTimelineItemDto> Timeline { get; set; } = new();
}
