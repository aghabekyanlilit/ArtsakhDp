using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Employees.Models.Responses;

public class UserResponse
{
    public string Id { get; set; }
    public string FullName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string Role { get; set; }
    public Language PreferredLanguage { get; set; }
    public bool? IsDisabled { get; set; }
    public string? DisableReason { get; set; }
    public bool? LockoutEnabled { get; set; }
    public bool? MessageLockoutEnabled { get; set; }
}
