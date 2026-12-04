using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.DTOs.Patient;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Services;

public class PatientService : IPatientService
{
    private readonly RadiologyDbContext _context;

    public PatientService(RadiologyDbContext context)
    {
        _context = context;
    }

    public async Task<PaginatedPatientsDto> GetPaginatedPatientsAsync(int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 5;
        if (pageSize > 50) pageSize = 50;

        var totalCount = await _context.Patients.CountAsync();
        var totalPages = totalCount == 0
            ? 1
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        if (page > totalPages) page = totalPages;

        // Project only the columns we need; DateOnly is formatted in memory because
        // ToString("yyyy-MM-dd") is not translated to SQL by Npgsql.
        var rows = await _context.Patients
            .AsNoTracking()
            .OrderBy(p => p.PatientId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.PatientId,
                p.FullName,
                p.DateOfBirth,
                p.ContactInfo,
                p.PhotoPath
            })
            .ToListAsync();

        var items = rows
            .Select(p => new PatientResponseDto
            {
                PatientId = p.PatientId,
                FullName = p.FullName,
                DateOfBirth = p.DateOfBirth.ToString("yyyy-MM-dd"),
                ContactInfo = p.ContactInfo,
                PhotoUrl = p.PhotoPath
            })
            .ToList();

        return new PaginatedPatientsDto
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    // TODO (Member 3): Implement CreatePatientAsync
    // TODO (Member 4): Implement GetPatientByIdAsync & UpdatePatientAsync
    // TODO (Member 5): Implement DeletePatientAsync
}
