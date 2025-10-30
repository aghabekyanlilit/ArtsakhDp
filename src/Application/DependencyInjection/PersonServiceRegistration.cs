using ArtsakhApp.Application.People.Commands;
using ArtsakhApp.Application.People.Queries;
using ArtsakhApp.Application.PersonFiles;
using ArtsakhApp.Application.PersonMerge;
using ArtsakhApp.Application.PersonRelationships;
using Microsoft.Extensions.DependencyInjection;

namespace ArtsakhApp.Application.DependencyInjection;
public static class PersonServiceRegistration
{
    public static IServiceCollection AddPersonServices(this IServiceCollection services)
    {
        services.AddScoped<IPersonCommandService, PersonCommandService>();
        services.AddScoped<IPersonQueryService, PersonQueryService>();

        services.AddScoped<IPersonRelationshipService, PersonRelationshipService>();
        services.AddScoped<IPersonFileService, PersonFileService>();
        services.AddScoped<IPersonMergeService, PersonMergeService>();

        return services;
    }
}
