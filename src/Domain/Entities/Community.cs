namespace ArtsakhApp.Domain.Entities;
public class Community : BaseAuditableEntity
{
    public string? Name { set; get; }
    public Guid ProvinceId { set; get; }
    public Province? Province { set; get; }
    public CommunityType CommunityType { get; set; }
    public DateTime? DisableTime { get; set; }
}
