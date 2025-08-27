using ArtsakhApp.Application._Settings.Models;

namespace ArtsakhApp.Application._Settings;
public interface IApplicationSettings
{
    SmsSenderSetting SmsSenderSetting { get; }
    VerificationCodeSetting VerificationCodeSetting { get; }
    EmailSenderSetting EmailSenderSetting { get; }
    ResetPasswordSetting ResetPasswordSetting { get; }
    FileServiceSettings FileServiceSettings { get; }
    EmployeeAccessSettings EmployeeAccessSettings { get; }
}
