using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.DTOs.Patient;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.Models;

namespace RadiologyHis.Api.Services;

public class PatientService : IPatientService
{
    private readonly RadiologyDbContext _context;
    private readonly IFileStorageService _fileStorage;

    public PatientService(RadiologyDbContext context, IFileStorageService fileStorage)
    {
        _context = context;
        _fileStorage = fileStorage;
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

    public async Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Photo is null) throw new InvalidDataException("A patient photo is required.");
        var photoPath = await _fileStorage.SavePatientPhotoAsync(dto.Photo, cancellationToken);
        try
        {
            var patient = new Patient
            {
                FullName = dto.FullName.Trim(),
                DateOfBirth = dto.DateOfBirth,
                ContactInfo = dto.ContactInfo.Trim(),
                PhotoPath = photoPath
            };
            _context.Patients.Add(patient);
            await _context.SaveChangesAsync(cancellationToken);

            return new PatientResponseDto
            {
                PatientId = patient.PatientId,
                FullName = patient.FullName,
                DateOfBirth = patient.DateOfBirth.ToString("yyyy-MM-dd"),
                ContactInfo = patient.ContactInfo,
                PhotoUrl = patient.PhotoPath
            };
        }
        catch
        {
            await _fileStorage.DeletePatientPhotoAsync(photoPath);
            throw;
        }
    }

    // TODO (Member 4): Implement GetPatientByIdAsync & UpdatePatientAsync
    // TODO (Member 5): Implement DeletePatientAsync
}
