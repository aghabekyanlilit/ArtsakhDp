using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace ArtsakhApp.Infrastructure.Services;
public class ApplicationSettings : IApplicationSettings
{
    private readonly IHostEnvironment _hostEnvironment;

    public SmsSenderSetting SmsSenderSetting { get; }
    public VerificationCodeSetting VerificationCodeSetting { get; }
    public EmailSenderSetting EmailSenderSetting { get; }
    public ResetPasswordSetting ResetPasswordSetting { get; }
    public FileServiceSettings FileServiceSettings { get; }
    public EmployeeAccessSettings EmployeeAccessSettings { get; }

    public ApplicationSettings(IConfiguration configuration, IHostEnvironment hostEnvironment)
    {
        _hostEnvironment = hostEnvironment;

        SmsSenderSetting = new SmsSenderSetting
        {
            VerificationCodeHashKey = configuration["SmsSender:VerificationCodeHashKey"],
            SenderUrl = configuration["SmsSender:url"],
            StatusUrl = configuration["SmsSender:statusUrl"],
            Login = configuration["SmsSender:login"],
            Originator = configuration["SmsSender:originator"],
            Password = configuration["SmsSender:password"],
            TestMode = Convert.ToBoolean(configuration["SmsSender:TestMode"])
        };

        VerificationCodeSetting = new VerificationCodeSetting
        {
            SmsCodeExpiration = Convert.ToInt32(configuration["VerificationCode:SmsCodeExpiration"]),
            EmailCodeExpiration = Convert.ToInt32(configuration["VerificationCode:EmailCodeExpiration"]),
            FailedAttemptsCnt = Convert.ToInt32(configuration["VerificationCode:FailedAttemptsCnt"]),
            LockTime = Convert.ToInt32(configuration["VerificationCode:LockTime"]),
            SmsAttemptsMaxCnt = Convert.ToInt32(configuration["VerificationCode:SmsAttemptsMaxCnt"]),
            EmailAttemptsMaxCnt = Convert.ToInt32(configuration["VerificationCode:EmailAttemptsMaxCnt"]),
            WrongCodeAttempt = Convert.ToInt32(configuration["VerificationCode:WrongCodeAttempt"]),
            CodeCheckMaxCnt = Convert.ToInt32(configuration["VerificationCode:CodeCheckMaxCnt"]),
            ResendInterval = Convert.ToInt32(configuration["VerificationCode:ResendInterval"]),
            ResendMaxAttempts = Convert.ToInt32(configuration["VerificationCode:ResendMaxAttempts"]),
            MaxDailyPhoneChangeAttempts = Convert.ToInt32(configuration["VerificationCode:MaxDailyPhoneChangeAttempts"]),
            MaxDailyEmailChangeAttempts = Convert.ToInt32(configuration["VerificationCode:MaxDailyEmailChangeAttempts"]),
            MaxDailyPhoneChanges = Convert.ToInt32(configuration["VerificationCode:MaxDailyPhoneChanges"]),
            MaxDailyEmailChanges = Convert.ToInt32(configuration["VerificationCode:MaxDailyEmailChanges"]),
            TwoFactorAttemptsMaxCnt = Convert.ToInt32(configuration["VerificationCode:TwoFactorAttemptsMaxCnt"]),
            IdentityVerifyMaxAttempts = Convert.ToInt32(configuration["VerificationCode:IdentityVerifyMaxAttempts"])
        };

        EmailSenderSetting = new EmailSenderSetting
        {
            ApiKey = configuration["EmailSender:ApiKey"],
            SenderEmail = configuration["EmailSender:SenderEmail"]
        };

        ResetPasswordSetting = new ResetPasswordSetting
        {
            ResetPasswordMaxLimit = Convert.ToInt32(configuration["ResetPassword:ResetPasswordMaxLimit"])
        };

        FileServiceSettings = new FileServiceSettings
        {
            AzureBlobStorageConnectionString = configuration["FileServiceSettings:AzureBlobStorageConnectionString"],
            AzureContainerName = configuration["FileServiceSettings:AzureContainerName"]
        };

        EmployeeAccessSettings = new EmployeeAccessSettings
        {
            AllowedIps = configuration
                .GetSection("EmployeeAccessSettings:AllowedIps")
                .Get<List<string>>() ?? new List<string>(),
            TestMode = Convert.ToBoolean(configuration["EmployeeAccessSettings:TestMode"])
        };
    }
}
