using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Queries;
public class GetPeopleForNotificationQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? BirthdateStart { get; set; }
    public string? BirthdateEnd { get; set; }
    public UserProgressStatus? Status { get; set; }
    public Guid? RegistrationAddressRepublicId { get; set; }
    public Guid? RegistrationAddressProvinceId { get; set; }
    public Guid? RegistrationAddressCommunityId { get; set; }
    public string? RegistrationAddressStreetAndNumber { get; set; }

    public Guid? ResidentialAddressRepublicId { get; set; }
    public Guid? ResidentialAddressProvinceId { get; set; }
    public Guid? ResidentialAddressCommunityId { get; set; }
    public string? ResidentialAddressStreetAndNumber { get; set; }

    public Guid? BirthplaceRepublicId { get; set; }
    public Guid? BirthplaceProvinceId { get; set; }
    public Guid? BirthplaceCommunityId { get; set; }
    public string? BirthplaceStreetAndNumber { get; set; }
}
