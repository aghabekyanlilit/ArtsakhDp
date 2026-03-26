namespace ArtsakhApp.Domain.Entities;

public class NewsTranslation : BaseAuditableEntity
{
    public Guid NewsVersionId { get; set; }
    public NewsVersion NewsVersion { get; set; } = default!;
    public Language Language { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
