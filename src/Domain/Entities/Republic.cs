namespace ArtsakhApp.Domain.Entities;
public class Republic : BaseAuditableEntity
{
    public RepublicType RepublicType { set; get; }
    public DateTimeOffset? DisableTime { get; set; }
    public ICollection<RepublicContent> RepublicContents { get; set; }
}
