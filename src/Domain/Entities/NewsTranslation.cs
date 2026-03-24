namespace ArtsakhApp.Domain.Entities;

public class NewsTranslation : BaseAuditableEntity
{
    public Guid NewsItemId { get; set; }
    public NewsItem NewsItem { get; set; }
    public Language Language { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
