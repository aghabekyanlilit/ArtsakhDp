namespace ArtsakhApp.Domain.Entities;
public class Province : BaseAuditableEntity
{
    public Guid RepublicId { get; set; }
    public Republic Republic { get; set; }
    public DateTimeOffset? DisableTime { get; set; }
    public ICollection<ProvinceContent> ProvinceContents { get; set; }
}
