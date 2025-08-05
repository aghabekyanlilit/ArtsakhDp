using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class NotificationUserFilterResponse
{
    public Guid Id { get; set; }
    public string? BirthdateStart { get; set; }
    public string? BirthdateEnd { get; set; }
    public Gender? Gender { get; set; }
    public UserProgressStatus? Status { get; set; }
    public Guid? RegistrationAddressRepublicId { get; set; }
    public Guid? RegistrationAddressProvinceId { get; set; }
    public Guid? RegistrationAddressCommunityId { get; set; }

    public Guid? ResidentialAddressRepublicId { get; set; }
    public Guid? ResidentialAddressProvinceId { get; set; }
    public Guid? ResidentialAddressCommunityId { get; set; }

    public Guid? BirthplaceRepublicId { get; set; }
    public Guid? BirthplaceProvinceId { get; set; }
    public Guid? BirthplaceCommunityId { get; set; }
}
