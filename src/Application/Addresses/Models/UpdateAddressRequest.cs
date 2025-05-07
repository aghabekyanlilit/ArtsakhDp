namespace ArtsakhApp.Application.Addresses.Models;
public class UpdateAddressRequest
{
    public Guid Id { get; set; }
    public Guid RepublicId { get; set; }
    public Guid? ProvinceId { get; set; }
    public Guid? CommunityId { get; set; }
    public string StreetAndNumber { get; set; }
}
