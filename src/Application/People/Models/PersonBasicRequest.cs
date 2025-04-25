using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models;
public class PersonBasicRequest
{
    public string? Firstname { get; set; }
    public string? Lastname { get; set; }
    public string? Middlename { get; set; }
    public string? SocialCard { get; set; }
    public DateTime Birthdate { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public Language Language { get; set; }
}
