using ArtsakhApp.Application._Common.Constants;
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
    public Guid? PersonId
    {
        get
        {
            var personIdString = _httpContextAccessor.HttpContext?.User?.FindFirst(CustomClaimTypes.PersonId)?.Value;
            return Guid.TryParse(personIdString, out var personId) ? personId : null;
        }
    }
    
    public bool IsInRole(string role)
    {
        bool? value = _httpContextAccessor.HttpContext?.User?.IsInRole(role);
        return value ?? false;
    }
}
