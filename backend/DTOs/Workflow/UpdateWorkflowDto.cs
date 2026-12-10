namespace RadiologyHis.Api.DTOs.Workflow;

// JSON body of PUT /api/workflows/{workflowId}.
// Same shape as create: a workflow row is fully replaceable, except its ids.
public class UpdateWorkflowDto
{
    public int? DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }
}
