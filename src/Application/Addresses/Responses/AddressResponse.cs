namespace ArtsakhApp.Application.Addresses.Responses;
public class AddressResponse
{
    public Guid Id { get; set; }
    public string? RepublicName { get; set; }
    public string? ProvinceName { get; set; }
    public string? CommunityName { get; set; }
    public string? StreetAndNumber { get; set; }
}

