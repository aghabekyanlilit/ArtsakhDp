namespace ArtsakhApp.Domain.Entities;
public class PersonFileBase : BaseAuditableEntity
{
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
    public Guid FileBaseId { get; set; }
    public FileBase FileBase { get; set; }
}
