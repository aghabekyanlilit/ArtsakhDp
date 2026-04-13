using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;

using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using ArtsakhApp.Domain.Entities;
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
using ArtsakhApp.Web.Services;

namespace ArtsakhApp.Web;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddWebServices(this IHostApplicationBuilder builder,
        IConfiguration configuration)
    {
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });


        builder.Services.AddQuartz(options =>
        {
            options.UseSimpleTypeLoader();
            options.UseInMemoryStore();
        });

        builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        //builder.Services.AddScoped<ITechnicalNotificationScheduler, TechnicalNotificationScheduler>();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<SharedResourceService>();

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

            configure.AddSecurity("JWT", [],
                new()
                {
                    Type = OpenApiSecuritySchemeType.ApiKey,
                    Name = "Authorization",
                    In = OpenApiSecurityApiKeyLocation.Header,
                    Description = "Type into the textbox: Bearer {your JWT token}."
                });

            configure.OperationProcessors.Add(new AspNetCoreOperationSecurityScopeProcessor("JWT"));
        });

        builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
        builder.Services.AddControllers(options =>
        {
            options.Filters.Add<FluentValidationFilter>();
            options.Filters.Add<RequireBodyForFromBodyActionsFilter>();
        })
            .AddViewLocalization()
            .AddDataAnnotationsLocalization();

        builder.Services.AddRazorPages();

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
            i.DefaultScheme = IdentityConstants.ApplicationScheme;
            i.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
            i.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        });


        builder.Services.AddIdentity<User, IdentityRole>(options =>
        {
            options.Lockout.MaxFailedAccessAttempts = 3;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            options.User.RequireUniqueEmail = true;

            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
        })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders()
            .AddDefaultUI();

        builder.Services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromMinutes(5);
        });

        builder.Services.AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore()
                    .UseDbContext<ApplicationDbContext>();

                options.UseQuartz();
            })
            .AddServer(options =>
            {
                options.SetAuthorizationEndpointUris("connect/authorize")
                    .SetTokenEndpointUris("connect/token")
                    .SetUserInfoEndpointUris("connect/userinfo")
                    .SetIntrospectionEndpointUris("connect/introspect")
                    .SetEndSessionEndpointUris("connect/logout");

                options.RegisterScopes(OpenIddictConstants.Permissions.Scopes.Email,
                    OpenIddictConstants.Permissions.Endpoints.EndSession,
                    OpenIddictConstants.Permissions.Scopes.Profile, OpenIddictConstants.Permissions.Scopes.Roles);

                options
                    .SetAccessTokenLifetime(TimeSpan.FromMinutes(10))
                    .SetIdentityTokenLifetime(TimeSpan.FromMinutes(5))
                    .SetRefreshTokenLifetime(TimeSpan.FromDays(7));

                options
                    .AllowAuthorizationCodeFlow()
                    .RequireProofKeyForCodeExchange()
                    .AllowRefreshTokenFlow();

                if (builder.Environment.IsProduction())
                {
                    var encryptionKeyBytes = Convert.FromBase64String(configuration["Identity:EncryptionKey"]!);
                    options.AddEncryptionKey(new SymmetricSecurityKey(encryptionKeyBytes));

                    var signingKeyStr = configuration["Identity:SigningKey"];
                    if (!string.IsNullOrEmpty(signingKeyStr))
                    {
                        var signingKeyBytes = Convert.FromBase64String(signingKeyStr);
                        options.AddSigningKey(new SymmetricSecurityKey(signingKeyBytes));
                    }
                    else
                    {
                        options.AddSigningKey(new SymmetricSecurityKey(encryptionKeyBytes));
                    }

                    options.UseAspNetCore()
                        .EnableAuthorizationEndpointPassthrough()
                        .EnableTokenEndpointPassthrough()
                        .EnableEndSessionEndpointPassthrough()
                        .EnableUserInfoEndpointPassthrough();
                }
                else
                {
                    options.DisableAccessTokenEncryption();

                    options.AddDevelopmentEncryptionCertificate()
                        .AddDevelopmentSigningCertificate();

                    options.UseAspNetCore()
                        .EnableAuthorizationEndpointPassthrough()
                        .EnableTokenEndpointPassthrough()
                        .EnableUserInfoEndpointPassthrough()
                        .EnableEndSessionEndpointPassthrough()
                        .DisableTransportSecurityRequirement();
                }
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();

                options.UseAspNetCore();
            });


        builder.Services.AddAuthorization();

        return builder;
    }
}
