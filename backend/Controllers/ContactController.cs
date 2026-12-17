using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RadiologyHis.Api.DTOs.Contact;
using RadiologyHis.Api.Services.Interfaces;

namespace RadiologyHis.Api.Controllers;

[ApiController]
[Route("api/contact")]
public class ContactController : ControllerBase
{
    private readonly IContactService _service;
    public ContactController(IContactService service) => _service = service;

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Create(CreateInquiryDto dto, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length > 120) errors["fullName"] = new[] { "Enter your name (up to 120 characters)." };
        if (string.IsNullOrWhiteSpace(dto.Email) || !MailAddress.TryCreate(dto.Email.Trim(), out _)) errors["email"] = new[] { "Enter a valid email address." };
        if ((dto.Phone?.Length ?? 0) > 40) errors["phone"] = new[] { "Phone must be 40 characters or fewer." };
        if (string.IsNullOrWhiteSpace(dto.Message) || dto.Message.Trim().Length > 4000) errors["message"] = new[] { "Enter a message up to 4000 characters." };
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));
        var result = await _service.CreateAsync(dto, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { result.InquiryId, result.Status, result.CreatedAt });
    }

    [Authorize(Roles = "Staff,Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) => Ok(await _service.GetAllAsync(cancellationToken));
}
