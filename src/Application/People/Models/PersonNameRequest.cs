using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models;
public class PersonNameRequest
{
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public Language Language { get; set; }
}
