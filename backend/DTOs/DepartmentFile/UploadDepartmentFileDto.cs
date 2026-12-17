using Microsoft.AspNetCore.Http;

namespace RadiologyHis.Api.DTOs.DepartmentFile;

public class UploadDepartmentFileDto
{
    public string Category { get; set; } = string.Empty;
    public int? WorkflowId { get; set; }
    public IFormFile? File { get; set; }
}
