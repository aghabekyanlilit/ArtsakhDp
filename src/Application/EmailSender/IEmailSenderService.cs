namespace ArtsakhApp.Application.EmailSender;
public interface IEmailSenderService
{
    Task<bool> SendEmailAsync(string toEmail, string subject, string plainTextContent, string htmlContent);
    Task<bool> SendBatchEmailsAsync(List<string> toEmail, List<string> subject, string plainTextContent, string htmlContent);
}
