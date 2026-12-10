namespace RadiologyHis.Api.DTOs.Patient;

// Result wrapper of IPatientService.GetPatientProfileAsync so the controller can
// answer 200 (Profile set), 403 (IsForbidden) or 404 (both empty/false).
public class PatientProfileResultDto
{
    public PatientProfileDto? Profile { get; set; }
    public bool IsForbidden { get; set; }

    public static PatientProfileResultDto Found(PatientProfileDto profile) => new() { Profile = profile };

    public static PatientProfileResultDto Forbidden() => new() { IsForbidden = true };

    public static PatientProfileResultDto NotFound() => new();
}
