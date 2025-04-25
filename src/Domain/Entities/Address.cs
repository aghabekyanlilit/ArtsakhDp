namespace ArtsakhApp.Domain.Entities;
public class Address : BaseAuditableEntity
{
    public Guid RepublicId { get; set; }
    public Republic? Republic { get; set; }
    public Guid? ProvinceId { get; set; }
    public Province? Province { get; set; }
    public Guid? CommunityId { get; set; }
    public Community? Community { get; set; }
    public string? StreetAndNumber { get; set; }
}
