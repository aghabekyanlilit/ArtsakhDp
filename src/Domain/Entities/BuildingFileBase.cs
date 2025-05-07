namespace ArtsakhApp.Domain.Entities;
public class BuildingFileBase : BaseAuditableEntity
{
    public Guid BuildingId { get; set; }
    public Building Building { get; set; }
    public Guid FileBaseId { get; set; }
    public FileBase FileBase { get; set; }
}
