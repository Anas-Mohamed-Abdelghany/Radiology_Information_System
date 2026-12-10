namespace RadiologyHis.Api.DTOs.Patient;

// One entry of a patient's combined activity history.
// ItemType tells the frontend what it is: "Workflow" today, "Appointment" and
// "File" once Person 3 / Person 4 add their tables to the profile query.
public class PatientTimelineItemDto
{
    public string ItemType { get; set; } = string.Empty;
    public int ReferenceId { get; set; }       // radiology_workflows.workflow_id (or the other table's id)
    public string Date { get; set; } = string.Empty;   // yyyy-MM-dd
    public string Title { get; set; } = string.Empty;      // e.g. "Report Ready"
    public string Subtitle { get; set; } = string.Empty;   // e.g. "MRI"
    public string Details { get; set; } = string.Empty;    // doctor + outcome + notes
}
