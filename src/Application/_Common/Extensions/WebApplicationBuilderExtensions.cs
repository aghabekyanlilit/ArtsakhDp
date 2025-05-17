using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace ArtsakhApp.Application._Common.Extensions;

public static class WebApplicationBuilderExtensions
{
    public static IConfiguration BuildConfiguration(this WebApplicationBuilder builder)
    {
        return new ConfigurationBuilder()
            .SetBasePath(builder.Environment.ContentRootPath)
            .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true)
            .AddEnvironmentVariables()
            .Build();
    }
}
