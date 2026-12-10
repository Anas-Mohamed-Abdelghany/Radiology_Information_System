namespace RadiologyHis.Api.DTOs.Workflow;

// Wire shape of a radiology workflow row. VisitDate is already formatted so the
// browser never has to deal with a timezone shift (DateOnly is not serialised by
// System.Text.Json on .NET 7 anyway).
public class WorkflowResponseDto
{
    public int WorkflowId { get; set; }
    public int PatientId { get; set; }
    public int? DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string VisitDate { get; set; } = string.Empty;   // yyyy-MM-dd
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
