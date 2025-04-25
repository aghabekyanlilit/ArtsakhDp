namespace ArtsakhApp.Domain.Entities;
public class Province : BaseAuditableEntity
{
    public string? Name { get; set; }
    public Guid RepublicId { get; set; }
    public Republic? Republic { get; set; }
    public DateTime? DisableTime { get; set; }
}
