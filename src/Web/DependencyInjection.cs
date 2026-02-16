using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Filters;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using NSwag;
using NSwag.Generation.Processors.Security;
using OpenIddict.Validation.AspNetCore;
using Quartz;

namespace ArtsakhApp.Web;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddWebServices(this IHostApplicationBuilder builder, IConfiguration configuration)
    {
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        builder.Services.AddQuartz(options =>
        {
            options.UseSimpleTypeLoader();
            options.UseInMemoryStore();
        });

        builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        //builder.Services.AddScoped<ITechnicalNotificationScheduler, TechnicalNotificationScheduler>();

        builder.Services.AddHttpContextAccessor();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<CustomExceptionHandler>();
        
        builder.Services.Configure<ApiBehaviorOptions>(options =>
            options.SuppressModelStateInvalidFilter = true);

        builder.Services.AddHttpClient();
        builder.Services.AddEndpointsApiExplorer();


        builder.Services.AddOpenApiDocument((configure, sp) =>
        {
            configure.Title = "ArtsakhApp API";
            
            configure.AddSecurity("JWT", [], new()
            {
                Type = OpenApiSecuritySchemeType.ApiKey,
                Name = "Authorization",
                In = OpenApiSecurityApiKeyLocation.Header,
                Description = "Type into the textbox: Bearer {your JWT token}."
            });

            configure.OperationProcessors.Add(new AspNetCoreOperationSecurityScopeProcessor("JWT"));
        });

        builder.Services.AddControllers(options =>
        {
            options.Filters.Add<FluentValidationFilter>();
            options.Filters.Add<RequireBodyForFromBodyActionsFilter>();
        });

        builder.Services.AddSignalR(hubOptions =>
        {
            hubOptions.EnableDetailedErrors = true;
            // hubOptions.ClientTimeoutInterval = TimeSpan.FromHours(1);
            // hubOptions.KeepAliveInterval = TimeSpan.FromMinutes(1);
        });

        builder.Services.AddHttpClient();
        builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        
        builder.Services.AddAuthentication(i =>
        {
            i.DefaultScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
        });
        
        builder.Services.AddOpenIddict()
            .AddValidation(options =>
            {
                options.SetIssuer(configuration["Identity:Issuer"]!);
                options.AddAudiences(configuration["Identity:ResourceClient"]!);

                options.UseIntrospection()
                    .SetClientId(configuration["Identity:ResourceClient"]!)
                    .SetClientSecret(configuration["Identity:ResourceClientSecret"]!);

                options.UseSystemNetHttp();
                options.UseAspNetCore();
            });

        builder.Services.AddAuthorization();
        
        return builder;
    }
}
