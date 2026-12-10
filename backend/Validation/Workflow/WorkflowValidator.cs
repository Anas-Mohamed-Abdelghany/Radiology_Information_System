using RadiologyHis.Api.DTOs.Workflow;

namespace RadiologyHis.Api.Validation.Workflow;

// Checks a workflow body BEFORE touching the database, for both create and update.
// Returns field name -> error message. Empty dictionary = valid.
// The allowed values mirror the CHECK constraints in database/schema.sql.
public static class WorkflowValidator
{
    public static readonly string[] AllowedStages =
        { "Scan Request", "Scan Performed", "Report Ready", "Follow-up" };

    public static readonly string[] AllowedScanTypes =
        { "X-Ray", "CT", "MRI", "Ultrasound", "Other" };

    private const int MaxDoctorNameLength = 120;   // radiology_workflows.doctor_name VARCHAR(120)
    private const int MaxOutcomeLength = 200;      // radiology_workflows.outcome VARCHAR(200)
    private const int MaxNotesLength = 2000;       // radiology_workflows.notes TEXT (sane UI cap)

    public static Dictionary<string, string[]> Validate(CreateWorkflowDto dto) =>
        Validate(dto?.DoctorName, dto?.Stage, dto?.ScanType, dto?.Outcome, dto?.Notes,
                 dto?.VisitDate ?? default);

    public static Dictionary<string, string[]> Validate(UpdateWorkflowDto dto) =>
        Validate(dto?.DoctorName, dto?.Stage, dto?.ScanType, dto?.Outcome, dto?.Notes,
                 dto?.VisitDate ?? default);

    private static Dictionary<string, string[]> Validate(
        string? doctorName, string? stage, string? scanType, string? outcome, string? notes, DateOnly visitDate)
    {
        var errors = new Dictionary<string, string[]>();

        if (!AllowedStages.Contains(stage ?? string.Empty))
            errors["Stage"] = new[] { $"Stage must be one of: {string.Join(", ", AllowedStages)}." };

        if (!AllowedScanTypes.Contains(scanType ?? string.Empty))
            errors["ScanType"] = new[] { $"Scan type must be one of: {string.Join(", ", AllowedScanTypes)}." };

        if (visitDate == default)
            errors["VisitDate"] = new[] { "Visit date is required." };

        if ((doctorName ?? string.Empty).Trim().Length > MaxDoctorNameLength)
            errors["DoctorName"] = new[] { $"Doctor name must be {MaxDoctorNameLength} characters or fewer." };

        if ((outcome ?? string.Empty).Trim().Length > MaxOutcomeLength)
            errors["Outcome"] = new[] { $"Outcome must be {MaxOutcomeLength} characters or fewer." };

        if ((notes ?? string.Empty).Trim().Length > MaxNotesLength)
            errors["Notes"] = new[] { $"Notes must be {MaxNotesLength} characters or fewer." };

        return errors;
    }
}
