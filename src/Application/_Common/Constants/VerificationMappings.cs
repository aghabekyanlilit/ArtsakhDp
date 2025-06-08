using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Constants;
public static class VerificationMappings
{
    public static readonly Dictionary<VerificationCodeType, ContactType> VerificationToContactMap = new()
    {
        { VerificationCodeType.RegistrationPhoneNumberVerify, ContactType.Phone },
        { VerificationCodeType.PasswordReset, ContactType.Phone },
        { VerificationCodeType.PhoneNumberVerify, ContactType.Phone },
        { VerificationCodeType.EmailVerification, ContactType.Email },
    };

    public static ContactType GetContactType(this VerificationCodeType codeType)
    {
        if (!VerificationToContactMap.TryGetValue(codeType, out var contactType))
            throw new ArgumentException($"Unsupported VerificationCodeType: {codeType}");

        return contactType;
    }
}
