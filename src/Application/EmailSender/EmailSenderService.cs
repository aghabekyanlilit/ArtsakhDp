using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application._Settings;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace ArtsakhApp.Application.EmailSender;

public class EmailSenderService : IEmailSenderService
{
    private readonly EmailSenderSetting _emailSenderSetting;
    private readonly ILogger<EmailSenderService> _logger;

    public EmailSenderService(
        IApplicationSettings settings,
        ILogger<EmailSenderService> logger
    )
    {
        _logger = logger;
        _emailSenderSetting = settings.EmailSenderSetting;
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string plainTextContent, string htmlContent,
        CancellationToken cancellationToken = default)
    {
        var client = new SendGridClient(_emailSenderSetting.ApiKey);

        var msg = MailHelper.CreateSingleEmail(
            new EmailAddress(_emailSenderSetting.SenderEmail),
            new EmailAddress(toEmail),
            subject,
            plainTextContent,
            htmlContent
        );

        var response = await client.SendEmailAsync(msg, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var bodyMessage = await response.Body.ReadAsStringAsync(cancellationToken);
            _logger.LogError( $"Failed to send email: {bodyMessage}");
        }

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> SendEmailsAsync(List<string> toEmails, string subject, string plainTextContent,
        string htmlContent, CancellationToken cancellationToken = default)
    {
        var client = new SendGridClient(_emailSenderSetting.ApiKey);

        var emailMessage = MailHelper.CreateSingleEmailToMultipleRecipients(
            new EmailAddress(_emailSenderSetting.SenderEmail),
            toEmails.Select(e => new EmailAddress(e)).ToList(),
            subject,
            plainTextContent,
            htmlContent
        );

        var response = await client.SendEmailAsync(emailMessage, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var bodyMessage = await response.Body.ReadAsStringAsync(cancellationToken);
            _logger.LogError( $"Failed to send multiple emails: {bodyMessage}");
        }

        return response.IsSuccessStatusCode;
    }
}
