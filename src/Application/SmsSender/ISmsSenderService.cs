using ArtsakhApp.Application.SmsSender.Models;

namespace ArtsakhApp.Application.SmsSender;
public interface ISmsSenderService
{
    Task<SmsSendResult> SendMessage(string phoneNumber, string message);
    Task<SmsStatusResponse> GetMessageStatus(long messageId);
    string GenerateVerificationCode();
    string HashVerificationCode(string verificationCode);
}
