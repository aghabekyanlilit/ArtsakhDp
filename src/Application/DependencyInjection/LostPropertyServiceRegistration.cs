using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.BuildingFiles;
using ArtsakhApp.Application.Buildings;
using ArtsakhApp.Application.CoOwners;
using ArtsakhApp.Application.LandFiles;
using ArtsakhApp.Application.Lands;
using ArtsakhApp.Application.LegalPeople;
using ArtsakhApp.Application.LegalPersonFiles;
using ArtsakhApp.Application.MovableProperties;
using ArtsakhApp.Application.MovablePropertyFiles;
using Microsoft.Extensions.DependencyInjection;

namespace ArtsakhApp.Application.DependencyInjection;
public static class LostPropertyServiceRegistration
{
    public static IServiceCollection AddLostPropertyServices(this IServiceCollection services)
    {
        // Building services
        services.AddScoped<IBuildingService, BuildingService>();
        services.AddScoped<IBuildingFileService, BuildingFileService>();

        // Land services
        services.AddScoped<ILandService, LandService>();
        services.AddScoped<ILandFileService, LandFileService>();

        // Movable property services
        services.AddScoped<IMovablePropertyService, MovablePropertyService>();
        services.AddScoped<IMovablePropertyFileService, MovablePropertyFileService>();

        // Legal people services
        services.AddScoped<ILegalPersonService, LegalPersonService>();
        services.AddScoped<ILegalPersonFileService, LegalPersonFileService>();

        // Asset co-ownership services
        services.AddScoped<IAssetCoOwnershipService, AssetCoOwnershipService>();
        services.AddScoped<ICoOwnerService, CoOwnerService>();

        return services;
    }
}
