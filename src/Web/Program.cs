using System.Globalization;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.DependencyInjection;
using ArtsakhApp.Infrastructure;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.Infrastructure.Middleware;
using ArtsakhApp.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using OfficeOpenXml;
using OpenIddict.Validation.AspNetCore;
using Serilog;
using Microsoft.AspNetCore.HttpOverrides;
using static OpenIddict.Abstractions.OpenIddictConstants.Permissions;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Warning()
    .WriteTo.File("Logs/log.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Services.AddLogging(loggingBuilder =>
    loggingBuilder.AddSerilog(dispose: true));


builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
    options.RequireHeaderSymmetry = false;
    options.ForwardLimit = null;
});


var configuration = builder.BuildConfiguration();

builder.AddApplicationServices(configuration);
builder.AddInfrastructureServices(configuration);
builder.AddWebServices(configuration);
   
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.SetIsOriginAllowed(origin => origin.StartsWith("https://localhost"))
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); 
    });
});

ExcelPackage.License.SetNonCommercialOrganization("ArtsakhAppProject");

var app = builder.Build();

app.UseForwardedHeaders();
app.UseHttpsRedirection();

app.UseCors("AllowAll");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("Content-Security-Policy", "frame-ancestors 'none'");
        await next(context);
    });
    
}

app.UseHealthChecks("/health");

var supportedCultures = new[] { "en", "ru", "hy" };

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("ru"),
    SupportedCultures = supportedCultures.Select(c => new CultureInfo(c)).ToList(),
    SupportedUICultures = supportedCultures.Select(c => new CultureInfo(c)).ToList(),
    RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new QueryStringRequestCultureProvider(),
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    }
});

var options = new DefaultFilesOptions();
options.DefaultFileNames.Clear();
options.DefaultFileNames.Add("index.html");
app.UseDefaultFiles(options);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "wwwroot")),
    RequestPath = ""
});

app.UseSwaggerUi(settings =>
{
    settings.Path = "/api";
    settings.DocumentPath = "/api/specification.json";
});


app.UseExceptionHandler(options => {});

app.UseAuthentication();
app.UseAuthorization();

app.UseEmployeeIpRestriction();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller}/{action=Index}/{id?}");

app.MapFallbackToFile("index.html");

await app.InitialiseDatabaseAsync();

app.MapHub<HubService>("/hub")
   .RequireAuthorization(new AuthorizeAttribute
   {
       AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme
   });

app.MapRazorPages();

app.Run();

public partial class Program;
