using RadiologyHis.Api.DTOs.Contact;
using RadiologyHis.Api.Models;

namespace RadiologyHis.Api.Services.Interfaces;

public interface IContactService
{
    Task<ContactInquiry> CreateAsync(CreateInquiryDto dto, CancellationToken cancellationToken);
    Task<IReadOnlyList<ContactInquiry>> GetAllAsync(CancellationToken cancellationToken);
}
