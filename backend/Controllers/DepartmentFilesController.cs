using System.Net.Mime;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RadiologyHis.Api.Authorization;
using RadiologyHis.Api.DTOs.DepartmentFile;
using RadiologyHis.Api.Services.Interfaces;
using RadiologyHis.Api.Validation.DepartmentFile;

namespace RadiologyHis.Api.Controllers;

// Department files endpoints (Phase 2 — Person 3):
//   GET    /api/patients/{patientId}/files -> 200 | 403 unauthorized role/patient | 404 no patient
//   POST   /api/patients/{patientId}/files -> 201 | 400 validation | 403 unauthorized role | 404 no patient
//   GET    /api/files/{fileId}/preview     -> 200 inline stream | 403 | 404 | 415 unsupported preview
//   GET    /api/files/{fileId}/download    -> 200 attachment stream | 403 | 404
//   DELETE /api/files/{fileId}             -> 200 | 403 unauthorized role | 404 no file
[ApiController]
[Route("api")]
[Authorize]
public class DepartmentFilesController : ControllerBase
{
    private readonly IDepartmentFileService _departmentFileService;

    public DepartmentFilesController(IDepartmentFileService departmentFileService)
    {
        _departmentFileService = departmentFileService;
    }

    [HttpGet("patients/{patientId:int}/files")]
    public async Task<IActionResult> List(int patientId, CancellationToken cancellationToken)
    {
        var result = await _departmentFileService.GetFilesByPatientAsync(
            patientId,
            CurrentUserId(),
            CurrentUserRole(),
            CurrentPatientIdClaim(),
            cancellationToken);

        if (result.IsForbidden)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You are not allowed to view files for this patient." });

        if (result.Files is null)
            return NotFound(new { message = $"Patient {patientId} was not found." });

        return Ok(result.Files);
    }

    [HttpPost("patients/{patientId:int}/files")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(int patientId, [FromForm] UploadDepartmentFileDto dto, CancellationToken cancellationToken)
    {
        if (!DepartmentFilePolicies.CanUpload(CurrentUserRole()))
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You are not allowed to upload department files." });

        var errors = await DepartmentFileValidator.ValidateAsync(dto, cancellationToken);
        if (errors.Count > 0) return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            var created = await _departmentFileService.UploadFileAsync(patientId, dto, CurrentUserId(), cancellationToken);
            if (created is null)
                return NotFound(new { message = $"Patient {patientId} was not found." });

            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("files/{fileId:int}/preview")]
    public async Task<IActionResult> Preview(int fileId, CancellationToken cancellationToken)
    {
        var result = await _departmentFileService.GetFileForAccessAsync(
            fileId,
            CurrentUserId(),
            CurrentUserRole(),
            CurrentPatientIdClaim(),
            isPreview: true,
            cancellationToken);

        if (result.IsForbidden)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You are not allowed to preview this department file." });

        if (result.IsUnsupportedPreview)
            return StatusCode(StatusCodes.Status415UnsupportedMediaType,
                new { message = "This file format cannot be previewed inline." });

        if (result.File is null)
            return NotFound(new { message = $"Department file {fileId} was not found." });

        var disposition = new ContentDisposition
        {
            Inline = true,
            FileName = result.File.OriginalName
        };
        Response.Headers.ContentDisposition = disposition.ToString();
        Response.Headers.XContentTypeOptions = "nosniff";

        return File(result.File.Content, result.File.ContentType);
    }

    [HttpGet("files/{fileId:int}/download")]
    public async Task<IActionResult> Download(int fileId, CancellationToken cancellationToken)
    {
        var result = await _departmentFileService.GetFileForAccessAsync(
            fileId,
            CurrentUserId(),
            CurrentUserRole(),
            CurrentPatientIdClaim(),
            isPreview: false,
            cancellationToken);

        if (result.IsForbidden)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You are not allowed to download this department file." });

        if (result.File is null)
            return NotFound(new { message = $"Department file {fileId} was not found." });

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(result.File.Content, result.File.ContentType, result.File.OriginalName);
    }

    [HttpDelete("files/{fileId:int}")]
    public async Task<IActionResult> Delete(int fileId, CancellationToken cancellationToken)
    {
        if (!DepartmentFilePolicies.CanDelete(CurrentUserRole()))
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Only authorized staff or administrators can delete department files." });

        var deleted = await _departmentFileService.DeleteFileAsync(fileId, cancellationToken);
        if (!deleted)
            return NotFound(new { message = $"Department file {fileId} was not found." });

        return Ok(new { deletedId = fileId });
    }

    private string CurrentUserRole() =>
        User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    private int CurrentUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private int? CurrentPatientIdClaim() =>
        int.TryParse(User.FindFirstValue("PatientId"), out var id) ? id : null;
}
