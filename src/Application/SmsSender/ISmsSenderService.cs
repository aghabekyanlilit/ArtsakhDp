namespace ArtsakhApp.Application.SmsSender;
public interface ISmsSenderService
{
    Task<bool> SendMessage(string phoneNumber, string message);
    string GenerateTempCode();
    string HashTempCode(string tempCode);
}
