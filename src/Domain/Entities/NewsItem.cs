using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Domain.Entities;

public class NewsItem : BaseAuditableEntity
{
    public DateTimeOffset PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }

    public Guid? MainImageId { get; set; }
    public FileMetadata MainImage { get; set; }

    public ICollection<NewsTranslation> Translations { get; set; } = new List<NewsTranslation>();
    public ICollection<NewsAdditionalImage> AdditionalImages { get; set; } = new List<NewsAdditionalImage>();
    public ICollection<NewsPdf> Pdfs { get; set; } = new List<NewsPdf>();
}
