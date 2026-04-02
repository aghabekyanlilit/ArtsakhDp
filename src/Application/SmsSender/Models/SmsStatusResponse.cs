namespace ArtsakhApp.Application.SmsSender.Models;

public class SmsStatusResponse
{
    public string? MessageId { get; set; }
    public string? MessageStatus { get; set; }
    public string? SubmitDate { get; set; }
    public string? DeliveryReceiptDate { get; set; }
    public string? ErrorMessage { get; set; }
}
