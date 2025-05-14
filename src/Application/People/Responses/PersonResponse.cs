namespace ArtsakhApp.Application.People.Responses;
public class PersonResponse
{
    public Guid Id { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public string SocialCard { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime Birthdate { get; set; }
    public string PhoneNumber { get; set; }
    public string Email { get; set; }
}
