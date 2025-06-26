using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationCodes.Models.Commands;
public class CheckVerificationCodeCommand
{
    public string SubscriberId { set; get; }
    public string? UserId { get; set; }
    public string Code { get; set; }
    public ContactType ContactType { get; set; }
    public VerificationCodeType CodeType { get; set; }
}

