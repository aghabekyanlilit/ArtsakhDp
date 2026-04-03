using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.News.Models.Commands;

public class UpdateNewsCommand
{
    public Guid Id { get; set; }
    public DateTime PublishDate { get; set; }
    public NewsStatus Status { get; set; }

    public Guid? MainImageId { get; set; }
    public List<Guid>? AdditionalImageIds { get; set; }
    public List<Guid>? PdfIds { get; set; }
    public List<NewsTranslationCommand>? Translations { get; set; }
}
