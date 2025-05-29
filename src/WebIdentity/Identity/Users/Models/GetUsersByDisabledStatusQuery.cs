using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Users.Models;

public class GetUsersByDisabledStatusQuery : PaginatedQuery
{
    public bool IsDisabled { get; set; }
    public Language Language { get; set; } 
}
