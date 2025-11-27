using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Queries;
public class GetPeopleByFilterQuery : PaginatedQuery
{
    public VerificationStatus? Status { get; set; }
    public Language? ClientLanguage { get; set; }
    public Language? Language { get; set; }
    public bool? ShowBaseOnly { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? SocialCard { get; set; }
    public IdentityDocumentType? IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public string? BirthdateStart { get; set; }
    public string? BirthdateEnd { get; set; }
    public Guid? RepublicId { get; set; }
    public Guid? ProvinceId { get; set; }
    public Guid? CommunityId { get; set; }
    public string? StreetAndNumber { get; set; }
    public bool IsDisabled { get; set; }
    public bool? IsUser { get; set; }
}
