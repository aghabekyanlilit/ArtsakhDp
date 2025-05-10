using ArtsakhApp.Application;
using ArtsakhApp.Infrastructure;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.Web;

var builder = WebApplication.CreateBuilder(args);

#region --- Environment configuration

var environment = builder.Environment;

#endregion

// Add services to the container.
builder.AddApplicationServices();
builder.AddInfrastructureServices();
builder.AddWebServices();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});


var app = builder.Build();

app.UseCors("AllowAll");

app.UseHealthChecks("/health");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapControllers();
app.MapDefaultControllerRoute();

if (environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwaggerUi(settings =>
    {
        settings.Path = "/api";
        settings.DocumentPath = "/api/specification.json";
    });
}

app.MapRazorPages();

app.MapFallbackToFile("index.html");

app.UseExceptionHandler(options => { });



app.Run();

public partial class Program { }
