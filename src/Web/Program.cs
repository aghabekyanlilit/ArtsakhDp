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
using Microsoft.Extensions.FileProviders;
using OfficeOpenXml;
using OpenIddict.Validation.AspNetCore;
using Serilog;
using static OpenIddict.Abstractions.OpenIddictConstants.Permissions;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Warning()
    .WriteTo.File("Logs/log.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Services.AddLogging(loggingBuilder =>
    loggingBuilder.AddSerilog(dispose: true));

var configuration = builder.BuildConfiguration();

builder.AddApplicationServices(configuration);
builder.AddInfrastructureServices(configuration);
builder.AddWebServices(configuration);
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .SetIsOriginAllowed(_ => true);
    });
});

ExcelPackage.License.SetNonCommercialOrganization("ArtsakhAppProject");

var app = builder.Build();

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

app.UseHealthChecks("/health");
app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsProduction())
{
    var browserPath = Path.Combine(app.Environment.WebRootPath!, "browser");

    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = new PhysicalFileProvider(browserPath),
        DefaultFileNames = { "index.html" }
    });

    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(browserPath),
        RequestPath = ""
    });
}


app.UseRouting();
app.UseCors("AllowAll");

app.UseSwaggerUi(settings =>
{
    settings.Path = "/api";
    settings.DocumentPath = "/api/specification.json";
});

app.UseExceptionHandler(options => { });

app.UseAuthentication();
app.UseAuthorization();

app.UseOpenApi(); // serves /swagger/v1/swagger.json (runtime)
//app.UseEmployeeIpRestriction();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller}/{action=Index}/{id?}");

app.MapFallbackToFile(app.Environment.IsProduction() ? "browser/index.html" : "index.html");

await app.InitialiseDatabaseAsync();

app.MapHub<HubService>("/hub")
   .RequireAuthorization(new AuthorizeAttribute
   {
       AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme
   });

app.MapRazorPages();

app.Run();

public partial class Program;
