using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Addresses.Models.Commands;
public class UpsertAddressCommand
{
    public Guid? Id { get; set; }
    public Guid? RepublicId { get; set; }
    public Guid? ProvinceId { get; set; }
    public Guid? CommunityId { get; set; }
    public string? StreetAndNumber { get; set; }
    public Language Language { get; set; }
}
