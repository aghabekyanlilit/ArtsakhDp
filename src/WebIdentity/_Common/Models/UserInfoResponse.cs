using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Responses;

namespace ArtsakhApp.WebIdentity._Common.Models;

public record UserInfoResponse(
    string Id,
    Guid? PersonId,
    string PhoneNumber,
    string FirstName,
    string LastName,
    string MiddleName,
    DateTime? Birthdate,
    string Email,
    List<string> Roles,
    bool EmailConfirmed,
    bool PhoneConfirmed,
    VerificationStatus? VerificationStatus,
    Language PreferredLanguage,
    List<EmployeePermissionResponse> Permissions
);
