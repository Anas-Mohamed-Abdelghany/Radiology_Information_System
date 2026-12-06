using RadiologyHis.Api.DTOs.Patient;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IPatientService
{
    Task<PaginatedPatientsDto> GetPaginatedPatientsAsync(int page, int pageSize);

    Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, CancellationToken cancellationToken = default);

    // Member 4: returns null when the patient does not exist (controller answers 404).
    Task<PatientResponseDto?> GetPatientByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PatientResponseDto?> UpdatePatientAsync(int id, UpdatePatientDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeletePatientAsync(int id, CancellationToken cancellationToken = default);
}
