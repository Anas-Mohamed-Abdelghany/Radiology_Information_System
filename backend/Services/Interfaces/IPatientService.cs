using RadiologyHis.Api.DTOs.Patient;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IPatientService
{
    Task<PaginatedPatientsDto> GetPaginatedPatientsAsync(int page, int pageSize);

    // TODO (Member 3): Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, IFormFile photo);
    // TODO (Member 4): Task<PatientResponseDto?> GetPatientByIdAsync(int id);
    // TODO (Member 4): Task<PatientResponseDto?> UpdatePatientAsync(int id, UpdatePatientDto dto, IFormFile? photo);
    // TODO (Member 5): Task<bool> DeletePatientAsync(int id);
}
