using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Users.Models;

public class GetUsersByRegistrationStatusQuery : PaginatedQuery
{
    public RegistrationStatus Status { get; set; }
    public Language Language { get; set; }
}
