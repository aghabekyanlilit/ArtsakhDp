using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models;
public class PersonBasicDto
{
    public string? Firstname { get; set; }
    public string? Lastname { get; set; }
    public string? Middlename { get; set; }
    public DateTime Birthdate { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public Language Language { get; set; }
}
