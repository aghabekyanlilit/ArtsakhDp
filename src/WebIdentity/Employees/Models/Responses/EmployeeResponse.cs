using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Responses;

namespace ArtsakhApp.WebIdentity.Employees.Models.Responses;

public class EmployeeResponse
{
    public string Id { get; set; }
    public Language? Language { get; set; }
    public string? Firstname { get; set; }
    public string? Lastname { get; set; }
    public string? Middlename { get; set; }
    public bool? IsLocalCitizen { get; set; }
    public string? SocialCard { get; set; }
    public DateTime? Birthdate { get; set; }
    public string? Email { get; set; }
    public string? CountryCode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Role { get; set; }
    public List<EmployeePermissionResponse> Permissions { get; set; }
}
