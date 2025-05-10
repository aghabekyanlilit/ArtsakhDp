using ArtsakhApp.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;
using OpenIddict.Abstractions;

namespace ArtsakhApp.Application.CurrentUsers;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? Id => _httpContextAccessor.HttpContext?.User?.Claims?.FirstOrDefault(c => c.Type == OpenIddictConstants.Claims.Subject)?.Value;
}
