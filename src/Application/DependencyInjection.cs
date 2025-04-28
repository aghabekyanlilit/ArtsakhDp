using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Communities;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.Provinces;
using ArtsakhApp.Application.Republics;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<IPersonService, PersonService>();
        builder.Services.AddScoped<IAddressService, AddressService>();
        builder.Services.AddScoped<IRepublicService, RepublicService>();
        builder.Services.AddScoped<IProvinceService, ProvinceService>();
        builder.Services.AddScoped<ICommunityService, CommunityService>();
        builder.Services.AddScoped<IPersonRelationshipService, PersonRelationshipService>();
    }
}
