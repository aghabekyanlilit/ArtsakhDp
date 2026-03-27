using System.Reflection;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Providers;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Audits;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.News;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.ProfilePhotos;
using ArtsakhApp.Application.Statistics;
using ArtsakhApp.Application.TimeProvider;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArtsakhApp.Application.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder, IConfiguration configuration)
    {
        builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        builder.Services.AddTransient<IFileStorageService, AzureBlobStorageService>();
        builder.Services.AddSingleton<IFileMetadataUrlHelper, FileMetadataUrlHelper>();
        builder.Services.AddSingleton<IDateTime, CurrentDateTime>();

        builder.Services.AddScoped<IFileMetadataService, FileMetadataService>();
        builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
        builder.Services.AddScoped<IPermissionCheckerService, PermissionCheckerService>();
        builder.Services.AddScoped<IProfilePhotoService, ProfilePhotoService>();
        builder.Services.AddScoped<IAuditService, AuditService>();
        builder.Services.AddScoped<ICodeGenerator, CodeGenerator>();
        builder.Services.AddScoped<IActionHistoryService, ActionHistoryService>();
        builder.Services.AddScoped<IStatisticsService, StatisticsService>();

        //signalr
        builder.Services.AddSingleton<IUserIdProvider, HubUserIdProvider>();

        builder.Services.AddAddressServices();
        builder.Services.AddPersonServices();
        builder.Services.AddLostPropertyServices();
        builder.Services.AddNotificationAndVerificationServices();
        builder.Services.AddScoped<INewsService, NewsService>();
    }
}
