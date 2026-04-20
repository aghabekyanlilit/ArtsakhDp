namespace ArtsakhApp.Application._Settings.Models;
public class VerificationCodeSetting
{
    public int SmsCodeExpiration { get; set; }
    public int EmailCodeExpiration { get; set; }
    public int LockTime { get; set; }
    public int FailedAttemptsCnt { get; set; }
    public int SmsAttemptsMaxCnt { get; set; }
    public int EmailAttemptsMaxCnt { get; set; }
    public int WrongCodeAttempt { get; set; }
    public int CodeCheckMaxCnt { get; set; }
    public int ResendInterval { get; set; }
    public int ResendMaxAttempts { get; set; }
    public int MaxDailyPhoneChangeAttempts { get; set; }
    public int MaxDailyEmailChangeAttempts { get; set; }
    public int MaxDailyPhoneChanges { get; set; }
    public int MaxDailyEmailChanges { get; set; }
    public int TwoFactorAttemptsMaxCnt { get; set; }
    public int IdentityVerifyMaxAttempts { get; set; }
}

