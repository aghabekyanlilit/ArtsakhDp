using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.Web.EndpointRegistrations;
using ArtsakhApp.WebIdentity.Services;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web;

public static class DependencyInjection
{
    public static void RegisterEndpoints(this WebApplication app)
    {
        app.RegisterRepublicsEndpoints();
        app.RegisterProvinceEndpoints();
        app.RegisterCommunityEndpoints();
        app.RegisterPersonEndpoints();
        app.RegisterPersonRelationshipEndpoints();
        app.RegisterFileBaseEndpoints();
    }

    public static void AddWebServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        builder.Services.AddScoped<ICurrentUser, CurrentUser>();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>();

        builder.Services.AddExceptionHandler<CustomExceptionHandler>();

        builder.Services.AddRazorPages();

        // Customise default API behaviour
        builder.Services.Configure<ApiBehaviorOptions>(options =>
            options.SuppressModelStateInvalidFilter = true);

        builder.Services.AddHttpClient();

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddOpenApiDocument((configure, sp) =>
        {
            configure.Title = "ArtsakhApp API";

        });
    }
}
