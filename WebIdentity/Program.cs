using System.Reflection;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.WebIdentity;
using ArtsakhApp.WebIdentity.Services;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using NSwag.Generation.Processors.Security;
using OpenIddict.Abstractions;
using Quartz;
using WebIdentityCore;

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

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();
