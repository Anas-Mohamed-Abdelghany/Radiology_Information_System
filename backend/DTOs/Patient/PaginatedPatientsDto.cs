namespace RadiologyHis.Api.DTOs.Patient;

public class PaginatedPatientsDto
{
    public List<PatientResponseDto> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
