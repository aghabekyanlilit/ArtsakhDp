using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.News.Models.Commands;

public class CreateNewsCommand
{
    public List<NewsTranslationCommand> Translations { get; set; }
    public DateTime PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }
    public IFormFile? MainImage { get; set; }
    public List<IFormFile>? AdditionalImages { get; set; } = new List<IFormFile>();
    public List<IFormFile>? PDFs { get; set; } = new List<IFormFile>();
}

public class NewsTranslationCommand
{
    public Language Language { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
