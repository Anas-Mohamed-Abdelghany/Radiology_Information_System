namespace RadiologyHis.Api.DTOs.DepartmentFile;

public class DepartmentFileResponseDto
{
    public int FileId { get; set; }
    public int PatientId { get; set; }
    public int? WorkflowId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string UploadedAt { get; set; } = string.Empty;
}
