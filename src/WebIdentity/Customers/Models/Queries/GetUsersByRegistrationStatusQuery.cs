using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Customers.Models.Queries;

public class GetUsersByRegistrationStatusQuery : PaginatedQuery
{
    public RegistrationStatus Status { get; set; }
    public Language Language { get; set; }
}
