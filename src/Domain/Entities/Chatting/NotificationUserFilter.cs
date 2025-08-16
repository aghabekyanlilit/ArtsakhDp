namespace ArtsakhApp.Domain.Entities.Chatting;

public class NotificationUserFilter : BaseEntity
{
    public string? BirthdateStart { get; set; }
    public string? BirthdateEnd { get; set; }
    public Gender? Gender { get; set; }
    public VerificationStatus? Status { get; set; }
    public Guid? RegistrationAddressRepublicId { get; set; }
    public Guid? RegistrationAddressProvinceId { get; set; }
    public Guid? RegistrationAddressCommunityId { get; set; }

    public Guid? ResidentialAddressRepublicId { get; set; }
    public Guid? ResidentialAddressProvinceId { get; set; }
    public Guid? ResidentialAddressCommunityId { get; set; }

    public Guid? BirthplaceRepublicId { get; set; }
    public Guid? BirthplaceProvinceId { get; set; }
    public Guid? BirthplaceCommunityId { get; set; }
    
    public Notification Notification { get; set; }
}
