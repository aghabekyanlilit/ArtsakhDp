using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.BuildingFileBases;
using ArtsakhApp.Application.Buildings;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Communities;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.FileBases;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.PersonFileBases;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Republics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ArtsakhApp.Application;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder, IConfiguration configuration)
    {
        builder.Services.AddTransient<IFileStorageService, AzureBlobStorageService>();

        builder.Services.AddScoped<IPersonService, PersonService>();
        builder.Services.AddScoped<IAddressService, AddressService>();
        builder.Services.AddScoped<IRepublicService, RepublicService>();
        builder.Services.AddScoped<IProvinceService, ProvinceService>();
        builder.Services.AddScoped<ICommunityService, CommunityService>();
        builder.Services.AddScoped<IPersonRelationshipService, PersonRelationshipService>();
        builder.Services.AddScoped<IFileMetadataService, FileMetadataService>();
        builder.Services.AddScoped<IPersonFileBaseService, PersonFileBaseService>();
        builder.Services.AddScoped<IBuildingService, BuildingService>();
        builder.Services.AddScoped<IBuildingFileBaseService, BuildingFileBaseService>();
        builder.Services.AddScoped<IAssetCoOwnershipService, AssetCoOwnershipService>();
        builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    }
}
