using ArtsakhApp.Domain.Entities.Chatting;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.Domain.Entities;

public class User : IdentityUser
{
    public Guid? PersonId { get; set; }
    public Person Person { get; set; }
    public string? CountryCode { get; set; }
    public DateTime CreatedAt { set; get; } = DateTime.UtcNow;
    public int EmailVerificationAttempts { set; get; }
    public int SmsVerificationAttempts { set; get; }
    public int FailedCodeAttemptsLockCount { get; set; }

    public int DailyPhoneChangeAttempts { get; set; }
    public int DailyEmailChangeAttempts { get; set; }

    public DateTime? LastPhoneChangeDate { get; set; }
    public DateTime? LastEmailChangeDate { get; set; }

    public string? PendingPhoneNumber { get; set; }
    public string? PendingEmail { get; set; }

    public DateTime? CodeLockoutEndTime { get; set; }
    public DateTime? DisableDate { get; set; }
    public string? DisableReason { get; set; }
    public Language PreferredLanguage { get; set; }
    public bool HasVerificationProgress =>
        PhoneNumberConfirmed &&
        EmailConfirmed &&
        Person != null &&
        Person.VerificationStatus == VerificationStatus.Pending;

    public bool IsTempUser => !HasVerificationProgress;
    public bool? HasAcceptedTerms { get; set; }

    public ICollection<UserNotification> UserNotifications { get; set; }
    public ICollection<UserMessage> UserMessages { get; set; }
    public EmployeeProfile? EmployeeProfile { get; set; }
    public Guid? ProfilePhotoId { get; set; }
    public FileMetadata? ProfilePhoto { get; set; }
}
