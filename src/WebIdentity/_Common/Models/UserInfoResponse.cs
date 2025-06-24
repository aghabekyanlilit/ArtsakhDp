namespace ArtsakhApp.WebIdentity._Common.Models;

public record UserInfoResponse(
    string Id,
    string PhoneNumber,
    string Firstname,
    string Lastname,
    string Middlename,
    string Email,
    List<string> Roles,
    bool EmailConfirmed,
    bool PhoneConfirmed,
    bool FullyVerified
);
