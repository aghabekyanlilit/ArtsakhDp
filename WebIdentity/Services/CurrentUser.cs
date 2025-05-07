using ArtsakhApp.Application.Common.Interfaces;
using OpenIddict.Abstractions;

namespace ArtsakhApp.WebIdentity.Services;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? Id => _httpContextAccessor.HttpContext?.User?.Claims?.FirstOrDefault(c => c.Type == OpenIddictConstants.Claims.Subject)?.Value;

    //ToDo : get user's personId
}
