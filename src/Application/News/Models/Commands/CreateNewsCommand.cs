using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.News.Models.Commands;

public class CreateNewsCommand
{
    public List<NewsTranslationCommand> Translations { get; set; }
    public string PublishDate { get; set; }
    public NewsStatus Status { get; set; }
    public Guid? MainImageId { get; set; }
    public List<Guid>? AdditionalImageIds { get; set; } = new List<Guid>();
    public List<Guid>? PdfIds { get; set; } = new List<Guid>();
}

public class NewsTranslationCommand
{
    public Language Language { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
