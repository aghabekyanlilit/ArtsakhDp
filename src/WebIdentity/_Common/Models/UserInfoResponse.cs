namespace ArtsakhApp.WebIdentity._Common.Models;

public record UserInfoResponse(
    string Id,
    string PhoneNumber,
    string Firstname,
    string Lastname,
    string Middlename,
    string Email,
    string Role,
    bool EmailConfirmed,
    bool PhoneConfirmed,
    bool FaceConfirmed,
    bool EkengConfirmed,
    bool FullyVerified,
    bool VerificationStepPassed
);
