namespace ArtsakhApp.Application.Addresses.Models.Responses;
public class AddressMiniResponse
{
    public Guid? RepublicId { get; set; }
    public string? RepublicName { get; set; }

    public Guid? ProvinceId { get; set; }
    public string? ProvinceName { get; set; }

    public Guid? CommunityId { get; set; }
    public string? CommunityName { get; set; }
}
