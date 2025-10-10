using System.Security.Claims;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Http;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace ArtsakhApp.Application.CurrentUsers;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly HashSet<string> EmployeeRoles = new()
    {
        Roles.SuperAdmin,
        Roles.Admin,
        Roles.Coordinator,
        Roles.Operator,
        Roles.Secretary
    };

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

    private IEnumerable<string> GetUserRoles()
    {
        return _httpContextAccessor.HttpContext?.User?.Claims
                   .Where(c => c.Type == Claims.Role)
                   .Select(c => c.Value) ?? Enumerable.Empty<string>();
    }

    /// <summary>
    /// Checks if the current user has any employee role
    /// </summary>
    public bool IsEmployee()
    {
        return GetUserRoles().Any(role => EmployeeRoles.Contains(role));
    }

    /// <summary>
    /// Checks if the current user is a customer (i.e., not an employee)
    /// </summary>
    public bool IsCustomer()
    {
        return !IsEmployee();
    }
}
