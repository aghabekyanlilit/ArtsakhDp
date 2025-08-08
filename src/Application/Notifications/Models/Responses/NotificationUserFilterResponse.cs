using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class NotificationUserFilterResponse
{
    public Guid Id { get; set; }
    public string? BirthdateStart { get; set; }
    public string? BirthdateEnd { get; set; }
    public Gender? Gender { get; set; }
    public VerificationStatus? Status { get; set; }

    public AddressMiniResponse? RegistrationAddress { get; set; }
    public AddressMiniResponse? ResidentialAddress { get; set; }
    public AddressMiniResponse? BirthplaceAddress { get; set; }
}
