using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities;

public class NewsItem : BaseAuditableEntity
{
    public Guid? CurrentPublishedVersionId { get; set; }
    public NewsVersion? CurrentPublishedVersion { get; set; }

    public ICollection<NewsVersion> Versions { get; set; } = new List<NewsVersion>();
}
