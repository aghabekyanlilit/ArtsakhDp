using ArtsakhApp.Application;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Infrastructure;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.WebIdentity;
using ArtsakhApp.WebIdentity._Common.Helpers;

var builder = WebApplication.CreateBuilder(args);

IConfiguration configuration = builder.BuildConfiguration();

builder.AddApplicationServices(configuration);
builder.AddInfrastructureServices(configuration);
builder.AddWebIdentity(configuration);

var app = builder.Build();

app.UseWebIdentity(builder.Environment);

await app.InitialiseDatabaseAsync();

app.MapRazorPages();

app.Run();
