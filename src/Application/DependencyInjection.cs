using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.BuildingFileBases;
using ArtsakhApp.Application.Buildings;
using ArtsakhApp.Application.Communities;
using ArtsakhApp.Application.FileBases;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.PersonFileBases;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Republics;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddTransient<IFileService, FileService>();

        builder.Services.AddScoped<IPersonService, PersonService>();
        builder.Services.AddScoped<IAddressService, AddressService>();
        builder.Services.AddScoped<IRepublicService, RepublicService>();
        builder.Services.AddScoped<IProvinceService, ProvinceService>();
        builder.Services.AddScoped<ICommunityService, CommunityService>();
        builder.Services.AddScoped<IPersonRelationshipService, PersonRelationshipService>();
        builder.Services.AddScoped<IFileBaseService, FileBaseService>();
        builder.Services.AddScoped<IPersonFileBaseService, PersonFileBaseService>();
        builder.Services.AddScoped<IBuildingService, BuildingService>();
        builder.Services.AddScoped<IBuildingFileBaseService, BuildingFileBaseService>();
        builder.Services.AddScoped<IAssetCoOwnershipService, AssetCoOwnershipService>();
    }
}
