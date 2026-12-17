namespace RadiologyHis.Api.Authorization;

/// <summary>
/// Explicit role allowlists for Department Files operations.
/// Unknown or newly introduced roles are denied by default.
/// </summary>
public static class DepartmentFilePolicies
{
    private static readonly HashSet<string> ViewAllPatientsRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin",
        "Staff",
        "Doctor",
        "Radiologist",
        "Technician",
        "Receptionist"
    };

    private static readonly HashSet<string> UploadRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin",
        "Staff",
        "Doctor",
        "Radiologist",
        "Technician",
        "Receptionist"
    };

    private static readonly HashSet<string> DeleteRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin",
        "Staff",
        "Radiologist",
        "Technician",
        "Receptionist"
    };

    public static bool IsPatientRole(string? role) =>
        string.Equals(role?.Trim(), "Patient", StringComparison.OrdinalIgnoreCase);

    public static bool CanViewAllPatients(string? role) =>
        !string.IsNullOrWhiteSpace(role) && ViewAllPatientsRoles.Contains(role.Trim());

    public static bool CanViewPatient(string? role, int targetPatientId, int currentUserId, int? currentPatientIdClaim = null)
    {
        if (CanViewAllPatients(role)) return true;

        if (IsPatientRole(role))
        {
            // Prefer an explicit PatientId claim if present; otherwise fall back to currentUserId
            // until Person 1's users/patients ownership column is merged.
            var ownerPatientId = currentPatientIdClaim ?? currentUserId;
            return ownerPatientId > 0 && ownerPatientId == targetPatientId;
        }

        return false;
    }

    public static bool CanUpload(string? role) =>
        !string.IsNullOrWhiteSpace(role) && UploadRoles.Contains(role.Trim());

    public static bool CanDelete(string? role) =>
        !string.IsNullOrWhiteSpace(role) && DeleteRoles.Contains(role.Trim());
}
