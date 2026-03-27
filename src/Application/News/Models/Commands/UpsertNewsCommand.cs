using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.News.Models.Commands;

public class UpsertNewsCommand
{
    public string? Id { get; set; }
    public List<NewsTranslationDto> Translations { get; set; } = new List<NewsTranslationDto>();
    public DateTimeOffset PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }
    public string? MainImage { get; set; }
    public List<string> AdditionalImages { get; set; } = new List<string>();
    public List<NewsPdfDto> Pdfs { get; set; } = new List<NewsPdfDto>();
}

public class NewsTranslationDto
{
    public Language Language { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class NewsPdfDto
{
    public string Name { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
}
