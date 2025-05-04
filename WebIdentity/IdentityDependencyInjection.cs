using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.WebIdentity.Services;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using NSwag.Generation.Processors.Security;
using OpenIddict.Abstractions;
using Quartz;
using WebIdentityCore;

namespace ArtsakhApp.WebIdentity;

public static class IdentityDependencyInjection
{
    public static WebApplicationBuilder AddWebIdentityCore(this WebApplicationBuilder builder)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(builder.Environment.ContentRootPath)
            .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true)
            .AddEnvironmentVariables()
            .Build();

        Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");

        builder.Services.AddRazorPages();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy.AllowAnyOrigin()
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        builder.Services.AddScoped<ICurrentUser, CurrentUser>();

        builder.AddApplicationServices();

        builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        builder.AddInfrastructureServices();

        builder.Services.AddDatabaseDeveloperPageExceptionFilter();
        builder.Services.AddExceptionHandler<CustomExceptionHandler>();
        
        // builder.Services
        //     .AddDefaultIdentity<User>()
        //     .AddRoles<IdentityRole>()
        //     .AddEntityFrameworkStores<ApplicationDbContext>();
        
        builder.Services.AddIdentity<User, IdentityRole>(options =>
            {
                options.Lockout.MaxFailedAccessAttempts = 3;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromHours(24);
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders()
            .AddDefaultUI();

        builder.Services.AddQuartz(options =>
        {
            options.UseSimpleTypeLoader();
            options.UseInMemoryStore();
        });

        builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        builder.Services.AddScoped<ApplicationDbContextInitialiser>();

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
                    .SetIntrospectionEndpointUris("connect/introspect");

                options.RegisterScopes(OpenIddictConstants.Permissions.Scopes.Email,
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

        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddOpenApiDocument((configure, sp) =>
        {
            configure.Title = "Identity ArtsakhBankLoans Customer API";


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

    public static IApplicationBuilder UseWebIdentityCore(this IApplicationBuilder app, IWebHostEnvironment env)
    {
        
        app.UseCors("AllowAll");

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
            app.UseMigrationsEndPoint();

            app.UseSwaggerUi(settings =>
            {
                settings.Path = "/api";
                settings.DocumentPath = "/api/specification.json";
            });
        }
        else
        {
            app.UseStatusCodePagesWithReExecute("~/error");
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseExceptionHandler(options => { });

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
            endpoints.MapDefaultControllerRoute();
            endpoints.MapRazorPages();
        });

        return app;
    }
}
