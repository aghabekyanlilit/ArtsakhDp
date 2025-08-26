using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class UpdatePersonNameRequest
{
    public Guid PersonId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string MiddleName { get; set; }
    public Language Language { get; set; }
}
