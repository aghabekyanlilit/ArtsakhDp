using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Queries;
public class GetPaginatedBuildingsQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? Code { get; set; }
    public string? CertificateNumber { get; set; }
    public decimal? MinArea { get; set; }
    public decimal? MaxArea { get; set; }
    public BuildingType? BuildingType { get; set; }
    public Guid? RepublicId { get; set; }
    public Guid? ProvinceId { get; set; }
    public Guid? CommunityId { get; set; }
    public string? StreetAndNumber { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
}
