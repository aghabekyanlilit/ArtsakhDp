namespace ArtsakhApp.Application.SmsSender;
public interface ISmsSenderService
{
    Task<bool> SendMessage(string phoneNumber, string message);
    string GenerateVerificationCode();
    string HashVerificationCode(string verificationCode);
}
