namespace RadiologyHis.Api.DTOs.DepartmentFile;

public class DepartmentFileListResultDto
{
    public List<DepartmentFileResponseDto>? Files { get; set; }
    public bool IsForbidden { get; set; }

    public static DepartmentFileListResultDto Found(List<DepartmentFileResponseDto> files) => new() { Files = files };
    public static DepartmentFileListResultDto Forbidden() => new() { IsForbidden = true };
    public static DepartmentFileListResultDto NotFound() => new();
}
