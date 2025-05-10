using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.WebIdentity;

var builder = WebApplication.CreateBuilder(args);

IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true)
    .AddEnvironmentVariables()
    .Build();

builder.AddWebIdentity(configuration);

var app = builder.Build();

app.UseWebIdentity(builder.Environment);
await app.InitialiseDatabaseAsync();
app.MapRazorPages();

app.Run();
