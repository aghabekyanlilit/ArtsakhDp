using ArtsakhApp.Infrastructure.Data;
using ArtsakhApp.WebIdentity;

var builder = WebApplication.CreateBuilder(args);

builder.AddWebIdentity();

var app = builder.Build();

app.UseWebIdentity(builder.Environment);
await app.InitialiseDatabaseAsync();
app.MapRazorPages();

app.Run();
