using RadiologyHis.Api.DTOs.Patient;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IPatientService
{
    Task<PaginatedPatientsDto> GetPaginatedPatientsAsync(int page, int pageSize);

    Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, int staffId, string staffName, string staffEmail, CancellationToken cancellationToken = default);

    // Member 4: returns null when the patient does not exist (controller answers 404).
    Task<PatientResponseDto?> GetPatientByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PatientResponseDto?> UpdatePatientAsync(int id, UpdatePatientDto dto, int staffId, string staffName, string staffEmail, CancellationToken cancellationToken = default);

    Task<bool> DeletePatientAsync(int id, int staffId, string staffName, string staffEmail, CancellationToken cancellationToken = default);

    // Person 2 (Phase 2): patient card + radiology workflows + merged timeline.
    // Result carries IsForbidden so the controller can answer 403 for a "Patient"
    // role user opening somebody else's profile, and null Profile for a 404.
    Task<PatientProfileResultDto> GetPatientProfileAsync(int patientId, int currentUserId, string currentUserRole, CancellationToken cancellationToken = default);
}
