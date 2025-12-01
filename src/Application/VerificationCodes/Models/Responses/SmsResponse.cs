namespace ArtsakhApp.Application.VerificationCodes.Models.Responses;
public class SmsResponse
{
    public bool Success { set; get; }
    public string Code { set; get; } //ToDo delete
    public DateTimeOffset ResendTime { set; get; }
    public string Message { set; get; }
}

