using ArtsakhApp.Application._Common.Interfaces;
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
using ArtsakhApp.Application.Employees;
using ArtsakhApp.Application.Employees.EmployeePermissions;
using ArtsakhApp.Application.Identity.AccountVerification;
using ArtsakhApp.Application.Identity.Auth;
using ArtsakhApp.Application.Identity.Registration;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Users;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Infrastructure.Employees;
using ArtsakhApp.Infrastructure.Employees.EmployeePermissions;
using ArtsakhApp.Infrastructure.Identity.AccountVerification;
using ArtsakhApp.Infrastructure.Identity.Auth;
using ArtsakhApp.Infrastructure.Identity.Registration;
using ArtsakhApp.Infrastructure._Common.Workers;
using ArtsakhApp.Infrastructure.TempUsers;
using ArtsakhApp.Infrastructure.Users;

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

        builder.Services.AddScoped<ApplicationDbContextInitialiser>();
        builder.Services.AddScoped<IRegistrationService, RegistrationService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<IEmployeePermissionService, EmployeePermissionService>();
        builder.Services.AddScoped<ITempUserService, TempUserService>();
        builder.Services.AddScoped<IAccountVerificationService, AccountVerificationService>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IEmployeeService, EmployeeService>();
        builder.Services.AddScoped<IUserTokenService, UserTokenService>();

        builder.Services.AddSingleton<INotificationJobQueue, NotificationJobQueue>();
        builder.Services.AddHostedService<IdentityWorker>();
        builder.Services.AddHostedService<FileCleanupBackgroundService>();
        builder.Services.AddHostedService<NotificationSendWorker>();
    }
}
