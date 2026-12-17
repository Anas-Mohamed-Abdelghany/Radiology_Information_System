namespace RadiologyHis.Api.Models;

// One object = one row of the "users" table.
public class Staff
{
    public int StaffId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;   // bcrypt hash, never the real password
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
