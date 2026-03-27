using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities;

public class NewsVersion : BaseAuditableEntity
{
    public Guid NewsItemId { get; set; }
    public NewsItem NewsItem { get; set; } = default!;

    public DateTimeOffset PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }

    public Guid? MainImageId { get; set; }
    public FileMetadata? MainImage { get; set; }

    public ICollection<NewsTranslation> Translations { get; set; } = new List<NewsTranslation>();
    public ICollection<NewsAdditionalImage> AdditionalImages { get; set; } = new List<NewsAdditionalImage>();
    public ICollection<NewsPdf> Pdfs { get; set; } = new List<NewsPdf>();
}
