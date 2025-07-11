using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonBaseAccountInfoResponse
{
    public string? Firstname { get; set; }
    public string? Lastname { get; set; }
    public string? Middlename { get; set; }
    public DateTime? Birthdate { get; set; }
    public Language? PreferredLanguage { get; set; }
    public bool IsLocalCitizen { get; set; }
    public string? SocialCard { get; set; }
    public string? CountryCode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public bool HasAccount { get; set; }
    public string? UserId { get; set; }
}

