namespace ArtsakhApp.Application._Settings.Models;
public class SmsSenderSetting
{
    public string? SenderUrl { get; set; }
    public string? Login { get; set; }
    public string? Password { get; set; }
    public string? VerificationCodeHashKey { get; set; }
    public bool TestMode { get; set; }
}

