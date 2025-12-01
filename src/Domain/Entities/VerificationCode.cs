namespace ArtsakhApp.Domain.Entities;
public class VerificationCode : BaseAuditableEntity
{
    public string CodeHash { get; set; }
    public string Code { get; set; } // todo delete this property
    public string Contact { get; set; }  // Could be email or phone
    public ContactType ContactType { get; set; }
    public string SubscriberId { get; set; }
    public string UserId { get; set; }

    public VerificationCodeType CodeType { get; set; }
    public int CodeCheckAttemptsCount { get; set; }
    public int CodeResendCount { get; set; }

    public DateTimeOffset ExpireAt { get; set; }
    public DateTimeOffset ResendTime { get; set; }
}
