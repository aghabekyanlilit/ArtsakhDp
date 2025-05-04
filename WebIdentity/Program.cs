using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.WebIdentity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews().PartManager.ApplicationParts.Clear();

builder.Services.AddControllersWithViews();

IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true)
    .AddEnvironmentVariables()
    .Build();

Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");

builder.AddWebIdentityCore();

var app = builder.Build();

app.UseWebIdentityCore(builder.Environment);
//await app.InitialiseDatabaseAsync();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();
