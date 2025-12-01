namespace ArtsakhApp.Domain.Entities;
public class Community : BaseAuditableEntity
{
    public Guid ProvinceId { set; get; }
    public Province Province { set; get; }
    public CommunityType CommunityType { get; set; }
    public DateTimeOffset? DisableTime { get; set; }
    public ICollection<CommunityContent> CommunityContents { get; set; }
}
