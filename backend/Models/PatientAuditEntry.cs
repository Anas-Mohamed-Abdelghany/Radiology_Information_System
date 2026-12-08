namespace RadiologyHis.Api.Models;

public class PatientAuditEntry
{
    public long AuditId { get; set; }
    public int PatientId { get; set; }
    public string Action { get; set; } = string.Empty;
    public int? StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string StaffEmail { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
}
