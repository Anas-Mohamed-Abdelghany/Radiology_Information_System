namespace RadiologyHis.Api.DTOs.DepartmentFile;

public class DepartmentFileContentDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "application/octet-stream";
    public string OriginalName { get; set; } = "file";
}

public class DepartmentFileAccessResultDto
{
    public DepartmentFileContentDto? File { get; set; }
    public bool IsForbidden { get; set; }
    public bool IsUnsupportedPreview { get; set; }

    public static DepartmentFileAccessResultDto Found(DepartmentFileContentDto file) => new() { File = file };
    public static DepartmentFileAccessResultDto Forbidden() => new() { IsForbidden = true };
    public static DepartmentFileAccessResultDto UnsupportedPreview() => new() { IsUnsupportedPreview = true };
    public static DepartmentFileAccessResultDto NotFound() => new();
}
