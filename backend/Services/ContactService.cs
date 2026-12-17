using Microsoft.EntityFrameworkCore;
using RadiologyHis.Api.Data;
using RadiologyHis.Api.DTOs.Contact;
using RadiologyHis.Api.Models;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Services;

public class ContactService : IContactService
{
    private readonly RadiologyDbContext _context;
    public ContactService(RadiologyDbContext context) => _context = context;

    public async Task<ContactInquiry> CreateAsync(CreateInquiryDto dto, CancellationToken cancellationToken)
    {
        var inquiry = new ContactInquiry { FullName = dto.FullName!.Trim(), Email = dto.Email!.Trim().ToLowerInvariant(), Phone = dto.Phone?.Trim() ?? "", Message = dto.Message!.Trim() };
        _context.ContactInquiries.Add(inquiry);
        await _context.SaveChangesAsync(cancellationToken);
        return inquiry;
    }

    public async Task<IReadOnlyList<ContactInquiry>> GetAllAsync(CancellationToken cancellationToken) =>
        await _context.ContactInquiries.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
}
