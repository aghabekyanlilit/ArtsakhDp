using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.Infrastructure.Data.Interceptors;
using ArtsakhApp.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArtsakhApp.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IHostApplicationBuilder builder, IConfiguration configuration)
    {
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;

        builder.Services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
        builder.Services.AddScoped<ISaveChangesInterceptor, AuditSaveChangesInterceptor>();

        builder.Services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseOpenIddict();
            options.UseNpgsql(connectionString);
        });
        
        builder.Services.AddScoped<IApplicationDbContext>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());

        builder.Services.AddSingleton<IApplicationSettings>(provider =>
            new ApplicationSettings(
                provider.GetRequiredService<IConfiguration>(),
                provider.GetRequiredService<IHostEnvironment>()));

        builder.Services.AddSingleton(TimeProvider.System);

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.CanPurge, policy =>
                policy.RequireRole(Roles.Admin));

            options.AddPolicy(Policies.EmployeeOnly, policy =>
                policy.RequireRole(
                    Roles.SuperAdmin,
                    Roles.Admin,
                    Roles.Coordinator,
                    Roles.Operator,
                    Roles.Secretary));
        });
    }
}
