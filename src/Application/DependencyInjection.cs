using System.Reflection;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.Audits;
using ArtsakhApp.Application.BuildingFiles;
using ArtsakhApp.Application.Buildings;
using ArtsakhApp.Application.Communities;
using ArtsakhApp.Application.ContactVerificationRequest;
using ArtsakhApp.Application.CoOwners;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.LandFiles;
using ArtsakhApp.Application.Lands;
using ArtsakhApp.Application.LegalPeople;
using ArtsakhApp.Application.LegalPersonFiles;
using ArtsakhApp.Application.MovableProperties;
using ArtsakhApp.Application.MovablePropertyFiles;
using ArtsakhApp.Application.Notifications;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.PersonFiles;
using ArtsakhApp.Application.PersonMerge;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.ProfilePhotos;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Republics;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Application.TechnicalNotifications;
using ArtsakhApp.Application.TechnicalNotifications.Interfaces;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationStatusHistories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArtsakhApp.Application;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder, IConfiguration configuration)
    {
        builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        builder.Services.AddTransient<IFileStorageService, AzureBlobStorageService>();
        builder.Services.AddSingleton<IFileMetadataUrlHelper, FileMetadataUrlHelper>();
        
        builder.Services.AddScoped<IPersonService, PersonService>();
        builder.Services.AddScoped<IAddressService, AddressService>();
        builder.Services.AddScoped<IRepublicService, RepublicService>();
        builder.Services.AddScoped<IProvinceService, ProvinceService>();
        builder.Services.AddScoped<ICommunityService, CommunityService>();
        builder.Services.AddScoped<IPersonRelationshipService, PersonRelationshipService>();
        builder.Services.AddScoped<IFileMetadataService, FileMetadataService>();
        builder.Services.AddScoped<IPersonFileService, PersonFileService>();
        builder.Services.AddScoped<IBuildingService, BuildingService>();
        builder.Services.AddScoped<IBuildingFileService, BuildingFileService>();
        builder.Services.AddScoped<IAssetCoOwnershipService, AssetCoOwnershipService>();
        builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
        builder.Services.AddScoped<ILandService, LandService>();
        builder.Services.AddScoped<ILandFileService, LandFileService>();
        builder.Services.AddScoped<IMovablePropertyService, MovablePropertyService>();
        builder.Services.AddScoped<IMovablePropertyFileService, MovablePropertyFileService>();
        builder.Services.AddScoped<ILegalPersonService, LegalPersonService>();
        builder.Services.AddScoped<ILegalPersonFileService, LegalPersonFileService>();
        builder.Services.AddScoped<IPermissionCheckerService, PermissionCheckerService>();
        builder.Services.AddScoped<IProfilePhotoService, ProfilePhotoService>();
        builder.Services.AddScoped<ITechnicalNotificationService, TechnicalNotificationService>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        
        builder.Services.AddSingleton<ISmsSenderService, SmsSenderService>();
        builder.Services.AddSingleton<IDateTime, CurrentDateTime>();

        builder.Services.AddTransient<IEmailSenderService, EmailSenderService>();

        builder.Services.AddScoped<IVerificationCodeService, VerificationCodeService>();
        builder.Services.AddScoped<IContactVerificationRequestService, ContactVerificationRequestService>();
        builder.Services.AddScoped<IVerificationStatusHistoryService, VerificationStatusHistoryService>();
        builder.Services.AddScoped<IAuditService, AuditService>();
        builder.Services.AddScoped<ICodeGenerator, CodeGenerator>();
        builder.Services.AddScoped<IPersonMergeService, PersonMergeService>();
        builder.Services.AddScoped<ICoOwnerService, CoOwnerService>();
        builder.Services.AddScoped<IVerificationManager, VerificationManager>();
        builder.Services.AddScoped<IActionHistoryService, ActionHistoryService>();
    }
}
