namespace RadiologyHis.Api.DTOs.Workflow;

// JSON body of POST /api/patients/{patientId}/workflows.
public class CreateWorkflowDto
{
    // TODO (Person 3/4): null while there is no doctors table; the name below is
    // what the UI actually shows today.
    public int? DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }
}
