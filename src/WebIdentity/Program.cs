using System.Globalization;
using System.Reflection;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application.DependencyInjection;
using ArtsakhApp.Infrastructure;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.WebIdentity;
using ArtsakhApp.WebIdentity._Common.Helpers;
using ArtsakhApp.WebIdentity.Resources;
using ArtsakhApp.WebIdentity.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

IConfiguration configuration = builder.BuildConfiguration();

builder.AddApplicationServices(configuration);
builder.AddInfrastructureServices(configuration);
builder.AddWebIdentity(configuration);

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddMvc()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();

builder.Services.AddSingleton<SharedResourceService>();

var app = builder.Build();
var supportedCultures = new[] { "en", "ru", "hy" };

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("ru"),
    SupportedCultures = supportedCultures.Select(c => new CultureInfo(c)).ToList(),
    SupportedUICultures = supportedCultures.Select(c => new CultureInfo(c)).ToList(),
    RequestCultureProviders = new List<IRequestCultureProvider> { new QueryStringRequestCultureProvider() }
});
app.UseStaticFiles();
app.UseRouting();

app.UseWebIdentity(builder.Environment);

await app.InitialiseDatabaseAsync();

app.MapRazorPages();

app.Run();
