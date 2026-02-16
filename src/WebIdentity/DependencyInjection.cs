using System.Reflection;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Filters;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.Infrastructure.Middleware;
using ArtsakhApp.Infrastructure.Services;
using ArtsakhApp.WebIdentity._Common.Workers;
using ArtsakhApp.WebIdentity.Employees;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions;
using ArtsakhApp.WebIdentity.Identity.AccountVerification;
using ArtsakhApp.WebIdentity.Identity.Auth;
using ArtsakhApp.WebIdentity.Identity.Registration;
using ArtsakhApp.WebIdentity.Services;
using ArtsakhApp.WebIdentity.Users;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using NSwag.Generation.Processors.Security;
using OpenIddict.Abstractions;
using Quartz;

namespace ArtsakhApp.WebIdentity;

public static class DependencyInjection
{
    public static WebApplicationBuilder AddWebIdentity(this WebApplicationBuilder builder, IConfiguration configuration)
    {
        Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");

        builder.Services.AddRazorPages();
        builder.Services.AddControllersWithViews(options =>
        {
            options.Filters.Add<FluentValidationFilter>();
            options.Filters.Add<RequireBodyForFromBodyActionsFilter>();
        });

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy.SetIsOriginAllowed(origin => origin.StartsWith("https://localhost"))
                   .AllowAnyHeader()
                   .AllowAnyMethod()
                   .AllowCredentials();
            });
        });

        builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        builder.Services.AddDatabaseDeveloperPageExceptionFilter();
        builder.Services.AddExceptionHandler<CustomExceptionHandler>();

        builder.Services.AddIdentity<User, IdentityRole>(options =>
            {
                options.Lockout.MaxFailedAccessAttempts = 3;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromHours(24);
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
            // enables immediate logout, after updating the user's stat.
            options.ValidationInterval = TimeSpan.Zero;
        });

        builder.Services.AddQuartz(options =>
        {
            options.UseSimpleTypeLoader();
            options.UseInMemoryStore();
        });

        builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        //builder.Services.AddScoped<ITechnicalNotificationScheduler, TechnicalNotificationScheduler>();

        builder.Services.AddScoped<ApplicationDbContextInitialiser>();
        builder.Services.AddScoped<IRegistrationService, RegistrationService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<IEmployeePermissionService, EmployeePermissionService>();
        builder.Services.AddScoped<ITempUserService, TempUserService>();
        builder.Services.AddScoped<IAccountVerificationService, AccountVerificationService>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IEmployeeService, EmployeeService>();
        builder.Services.AddScoped<IUserTokenService, UserTokenService>();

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
                    options.AddEncryptionKey(new SymmetricSecurityKey(
                            Convert.FromBase64String("DRjd/GnduI3Efzen9V9BvbNUfc/VKgXltV7Kbk9sMkY=")))
                        .AddEphemeralSigningKey();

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
                options.SetIssuer(configuration["Identity:Issuer"]!);
                options.AddAudiences(configuration["Identity:ResourceClient"]!);

                options.UseIntrospection()
                    .SetClientId(configuration["Identity:ResourceClient"]!)
                    .SetClientSecret(configuration["Identity:ResourceClientSecret"]!);

                options.UseSystemNetHttp();

                options.UseAspNetCore();

                options.UseSystemNetHttp();
            });

        builder.Services.AddHostedService<IdentityWorker>();

        //builder.Services.AddSignalR(hubOptions =>
        //{
        //    hubOptions.EnableDetailedErrors = true;
        //    // hubOptions.ClientTimeoutInterval = TimeSpan.FromHours(1);
        //    // hubOptions.KeepAliveInterval = TimeSpan.FromMinutes(1);
        //});

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddOpenApiDocument((configure, sp) =>
        {
            configure.Title = "Identity API";

            configure.AddSecurity("JWT", Enumerable.Empty<string>(),
                new OpenApiSecurityScheme
                {
                    Type = OpenApiSecuritySchemeType.ApiKey,
                    Name = "Authorization",
                    In = OpenApiSecurityApiKeyLocation.Header,
                    Description = "Type into the textbox: Bearer {your JWT token}."
                });

            configure.OperationProcessors.Add(new AspNetCoreOperationSecurityScopeProcessor("JWT"));
        });

        return builder;
    }

    public static IApplicationBuilder UseWebIdentity(this IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseCors("AllowAll");
        
        app.InjectIfDevelopment(env);
        app.InjectIfProduction(env);
        
        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseExceptionHandler(_ => { });

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEmployeeIpRestriction();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
            endpoints.MapDefaultControllerRoute();
            endpoints.MapRazorPages();
            endpoints.MapHub<HubService>("/hub");
        });

        return app;
    }

    private static IApplicationBuilder InjectIfDevelopment(this IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (!env.IsDevelopment())
        {
            return app;
        }

        app.UseDeveloperExceptionPage();
        app.UseMigrationsEndPoint();

        app.UseSwaggerUi(settings =>
        {
            settings.Path = "/api";
            settings.DocumentPath = "/api/specification.json";
        });

        return app;
    }

    private static IApplicationBuilder InjectIfProduction(this IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (!env.IsProduction())
        {
            return app;
        }

        app.UseStatusCodePagesWithReExecute("~/error");

        return app;
    }
}
