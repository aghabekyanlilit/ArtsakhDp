using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands;
public class UpdatePersonNameRequest
{
    public Guid PersonId { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public Language Language { get; set; }
}
