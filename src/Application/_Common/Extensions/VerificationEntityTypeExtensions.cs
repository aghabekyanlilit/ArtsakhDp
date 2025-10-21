using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Extensions;
public static class VerificationEntityTypeExtensions
{
    public static EntityType ToEntityType(this VerificationEntityType verificationEntityType)
    {
        return verificationEntityType switch
        {
            VerificationEntityType.Person => EntityType.Person,
            VerificationEntityType.Building => EntityType.Building,
            VerificationEntityType.Land => EntityType.Land,
            VerificationEntityType.MovableProperty => EntityType.MovableProperty,
            VerificationEntityType.LegalPerson => EntityType.LegalPerson,
            _ => EntityType.None
        };
    }
}
