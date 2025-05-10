using ArtsakhApp.WebIdentity;

var builder = WebApplication.CreateBuilder(args);

builder.AddWebIdentityCore();

var app = builder.Build();

app.UseWebIdentityCore(builder.Environment);
//await app.InitialiseDatabaseAsync();
app.MapRazorPages();

app.Run();
