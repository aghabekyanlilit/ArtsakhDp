using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.News.Models.Responses;

public class NewsTranslationResponse
{
    public Language Language { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}

public class NewsResponse
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public DateTimeOffset PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }
}

public class NewsDetailResponse
{
    public Guid Id { get; set; }
    public DateTimeOffset PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }
    public FileMetadataResponse? MainImage { get; set; }
    public List<NewsTranslationResponse> Translations { get; set; } = new List<NewsTranslationResponse>();
    public List<FileMetadataResponse> AdditionalImages { get; set; } = new List<FileMetadataResponse>();
    public List<FileMetadataResponse> Pdfs { get; set; } = new List<FileMetadataResponse>();
}
