namespace RadiologyHis.Api.Models;

// One row of "department_files": a scan, report, or referral attached to a patient
// and optionally linked to a radiology workflow stage (Phase 2 — Person 3).
public class DepartmentFile
{
    public int FileId { get; set; }
    public int PatientId { get; set; }
    public int? WorkflowId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int? UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; }
}
