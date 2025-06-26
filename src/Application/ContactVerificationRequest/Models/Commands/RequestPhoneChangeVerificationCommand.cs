namespace ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;
public class RequestPhoneChangeVerificationCommand
{
    public string SubscriberId { get; set; }
    public string CountryCode { get; set; }
    public string NewPhoneNumber { get; set; }
}
