namespace RadiologyHis.Api.Models;

// One row of "radiology_workflows": one step of one patient's radiology journey
// (Phase 2 — Person 2), e.g. "Scan Request" -> "Scan Performed" -> "Report Ready".
public class RadiologyWorkflow
{
    public int WorkflowId { get; set; }
    public int PatientId { get; set; }

    // TODO (Person 3/4): there is no "doctors" table yet, so the id stays nullable
    // and the name is denormalised. Add the FK to doctors(doctor_id) once it exists.
    public int? DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    public string Stage { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }

    // TODO (Person 3/4): points at staff.staff_id today (the only auth table).
    // When the users table replaces staff, repoint this column and the seed script.
    public int? CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
