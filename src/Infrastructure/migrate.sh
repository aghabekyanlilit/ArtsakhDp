run from src/WebIdentity
dotnet-ef migrations add Initial -p ../Infrastructure/Infrastructure.csproj -s WebIdentity.csproj -c ApplicationDbContext -v -o ../Infrastructure/Data/Migrations
dotnet-ef database update  -p ../Infrastructure/Infrastructure.csproj -s WebIdentity.csproj -c ApplicationDbContext -v 



