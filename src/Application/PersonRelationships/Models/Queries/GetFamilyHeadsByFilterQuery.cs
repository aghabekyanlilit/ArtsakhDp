using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Queries;
public class GetFamilyHeadsByFilterQuery : PaginatedQuery
{
    public Language Language { get; set; }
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
    public VerificationStatus? VerificationStatus { get; set; }
    public int? MinFamilyMembersCount { get; set; }
    public int? MaxFamilyMembersCount { get; set; }
}
