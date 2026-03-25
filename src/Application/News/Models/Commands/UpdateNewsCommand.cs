using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.News.Models.Commands;

public class UpdateNewsCommand
{
    public Guid Id { get; set; }
    public List<NewsTranslationCommand>? Translations { get; set; }
    public DateTime PublishDate { get; set; }
    public NewsState State { get; set; }
    public NewsStatus Status { get; set; }

    public IFormFile? MainImage { get; set; }
    public List<IFormFile>? AdditionalImages { get; set; }
    public List<IFormFile>? PDFs { get; set; }

}
