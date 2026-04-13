using System.Security.Claims;
using System.Net;

using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Infrastructure.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArtsakhApp.Infrastructure.Middleware;

public class EmployeeIpRestrictionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly EmployeeAccessSettings _employeeAccessSettings;
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;

    public EmployeeIpRestrictionMiddleware(RequestDelegate next, IApplicationSettings settings,
        IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _next = next;
        _employeeAccessSettings = settings.EmployeeAccessSettings;
        _serviceProvider = serviceProvider;
        _configuration = configuration;

        var loginUrl = configuration["Urls:LoginUrl"]!;
        _loginPath = new Uri(loginUrl).AbsolutePath.ToLower();
    }

    private readonly string _loginPath;

    public async Task InvokeAsync(HttpContext context)
    {
        if (_employeeAccessSettings.TestMode)
        {
            await _next(context);
            return;
        }

        var loginUrl = _configuration["Urls:LoginUrl"]!;
        var loginPath = _loginPath;

        var path = context.Request.Path.Value?.ToLower() ?? string.Empty;

        // Skip restriction for login, identity, and OIDC endpoints to avoid redirect loops during authentication
        if (path.Contains(loginPath) || 
            path.StartsWith("/connect/") || 
            path.StartsWith("/identity/") ||
            path.Contains("accessdenied"))
        {
            await _next(context);
            return;
        }

        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var user = await dbContext.Users
                .Include(u => u.EmployeeProfile)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user?.EmployeeProfile != null)
            {
                var remoteIp = context.Connection.RemoteIpAddress;

                if (remoteIp != null)
                {
                    // Normalize to IPv4 for comparison if it's a mapped address
                    var ipString = remoteIp.IsIPv4MappedToIPv6 
                        ? remoteIp.MapToIPv4().ToString() 
                        : remoteIp.ToString();

                    if (!_employeeAccessSettings.AllowedIps.Contains(ipString))
                    {
                        // Return 403 Forbidden instead of redirecting to login to avoid infinite redirect loops
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsync("Access denied: Employee access is restricted to allowed IP addresses.");
                        return;
                    }
                }
            }
        }

        await _next(context);
    }
}

public static class EmployeeIpRestrictionMiddlewareExtensions
{
    public static IApplicationBuilder UseEmployeeIpRestriction(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<EmployeeIpRestrictionMiddleware>();
    }
}
