namespace ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;
public class RequestEmailChangeVerificationCommand
{
    public string SubscriberId { get; set; }
    public string NewEmail { get; set; }
}
