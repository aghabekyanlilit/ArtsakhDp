using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.DependencyInjection;
using ArtsakhApp.Infrastructure;
using ArtsakhApp.Infrastructure.Middleware;
using ArtsakhApp.Web;
using OfficeOpenXml;
using Serilog;
using static OpenIddict.Abstractions.OpenIddictConstants.Permissions;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.File("Logs/log.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Services.AddLogging(loggingBuilder =>
    loggingBuilder.AddSerilog(dispose: true));


var configuration = builder.BuildConfiguration();

builder.Services.AddSignalR();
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
app.UseStaticFiles();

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

app.MapHub<HubService>("/hub");

app.Run();

public partial class Program;
