namespace ArtsakhApp.Domain.Entities;
public class Republic : BaseAuditableEntity
{
    public string? Name { get; set; }
    public RepublicType RepublicType { set; get; }
    public DateTime? DisableTime { get; set; }
}
