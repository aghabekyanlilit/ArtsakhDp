using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.News.Models.Responses;

public class NewsPublicDetailResponse
{
    public Guid Id { get; set; }
    public DateTimeOffset PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }
    public string Title { get; set; } = default!;
    public string Description { get; set; } = default!;
    public FileMetadataResponse? MainImage { get; set; }
    public List<FileMetadataResponse> AdditionalImages { get; set; } = new();
    public List<FileMetadataResponse> Pdfs { get; set; } = new();
}
