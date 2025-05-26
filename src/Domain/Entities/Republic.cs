namespace ArtsakhApp.Domain.Entities;
public class Republic : BaseAuditableEntity
{
    public RepublicType RepublicType { set; get; }
    public DateTime? DisableTime { get; set; }
    public ICollection<RepublicContent> RepublicContents { get; set; }
}
