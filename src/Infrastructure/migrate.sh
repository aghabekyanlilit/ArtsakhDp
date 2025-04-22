run from src/Web
dotnet-ef migrations add AddedPeople -p ../Infrastructure/Infrastructure.csproj -s Web.csproj -c ApplicationDbContext -v -o ../Infrastructure/Persistence/AppMigrations
dotnet-ef database update  -p ../Infrastructure/Infrastructure.csproj -s Web.csproj -c ApplicationDbContext -v 
