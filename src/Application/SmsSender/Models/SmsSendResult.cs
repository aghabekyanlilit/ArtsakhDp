namespace ArtsakhApp.Application.SmsSender.Models;

public class SmsSendResult
{
    public bool Success { get; set; }
    public long? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
}
