using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application._Settings;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace ArtsakhApp.Application.EmailSender;
public class EmailSenderService : IEmailSenderService
{
    private readonly EmailSenderSetting _emailSenderSetting;

    public EmailSenderService(
        IApplicationSettings settings
    )
    {
        _emailSenderSetting = settings.EmailSenderSetting;
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string plainTextContent, string htmlContent)
    {
        var client = new SendGridClient(_emailSenderSetting.ApiKey);

        var msg = MailHelper.CreateSingleEmail(
            new EmailAddress(_emailSenderSetting.SenderEmail),
            new EmailAddress(toEmail),
            subject,
            plainTextContent,
            htmlContent
        );

        var response = await client.SendEmailAsync(msg);

        if (!response.IsSuccessStatusCode)
        {
            var bodyMessage = await response.Body.ReadAsStringAsync();
            //    Log.Logger.Fatal($"Failed to send email to {to} {Environment.NewLine} {bodyMessage}");
        }

        return response.IsSuccessStatusCode;
    }

    //TODO
    public async Task<bool> SendBatchEmailsAsync(List<string> toEmail, List<string> subject, string plainTextContent, string htmlContent)
    {
        // var client = new SendGridClient(_emailSenderSetting.ApiKey);
        //
        // var msg = MailHelper.CreateSingleEmail(
        //     new EmailAddress(_emailSenderSetting.SenderEmail),
        //     new EmailAddress(toEmail),
        //     subject,
        //     plainTextContent,
        //     htmlContent
        // );
        //
        // var response = await client.SendEmailAsync(msg);
        //
        // if (!response.IsSuccessStatusCode)
        // {
        //     var bodyMessage = await response.Body.ReadAsStringAsync();
        //     //    Log.Logger.Fatal($"Failed to send email to {to} {Environment.NewLine} {bodyMessage}");
        // }
        //
        // return response.IsSuccessStatusCode;

        await Task.Delay(100);
        return true;
    }
}
