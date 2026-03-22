namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonSearchMinimalResponse
{
    public Guid Id { get; set; }
    public string FullName { get; set; }
    public DateTime Birthdate { get; set; }
    public string? SocialCard { get; set; }
}
