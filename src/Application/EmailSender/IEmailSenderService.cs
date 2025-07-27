namespace ArtsakhApp.Application.EmailSender;

public interface IEmailSenderService
{
    Task<bool> SendEmailAsync(string toEmail, string subject, string plainTextContent, string htmlContent,
        CancellationToken cancellationToken = default);

    Task<bool> SendEmailsAsync(List<string> toEmails, string subject, string plainTextContent, string htmlContent,
        CancellationToken cancellationToken = default);
}
