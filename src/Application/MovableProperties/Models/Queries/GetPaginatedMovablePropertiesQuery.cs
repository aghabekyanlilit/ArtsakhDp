using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Models.Queries;
public class GetPaginatedMovablePropertiesQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? Code { get; set; }
    public string? Brand { get; set; }
    public string? BodyType { get; set; }
    public string? ReleaseDateStart { get; set; }
    public string? ReleaseDateEnd { get; set; }
    public string? VinCode { get; set; }
    public string? RegistrationNumber { get; set; }
    public MovablePropertyType? Type { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
}
