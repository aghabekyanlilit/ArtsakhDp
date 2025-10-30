using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Communities;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Republics;
using Microsoft.Extensions.DependencyInjection;

namespace ArtsakhApp.Application.DependencyInjection;
public static class AddressServiceRegistration
{
    public static IServiceCollection AddAddressServices(this IServiceCollection services)
    {
        services.AddScoped<IAddressService, AddressService>();

        services.AddScoped<IRepublicService, RepublicService>();
        services.AddScoped<IProvinceService, ProvinceService>();
        services.AddScoped<ICommunityService, CommunityService>();

        return services;
    }
}
