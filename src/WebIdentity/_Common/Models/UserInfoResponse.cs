using ArtsakhApp.Domain.Enums;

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
    bool HasVerificationProgress,
    Language PreferredLanguage
);
