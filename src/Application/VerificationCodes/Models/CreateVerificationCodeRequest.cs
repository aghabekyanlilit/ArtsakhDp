using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationCodes.Models;
public class CreateVerificationCodeRequest
{
    public string CodeHash { get; set; }
    public string Code { get; set; }
    public string Contact { get; set; }
    public ContactType ContactType { get; set; }
    public string SubscriberId { get; set; }
    public VerificationCodeType VerificationCodeType { get; set; }
}

