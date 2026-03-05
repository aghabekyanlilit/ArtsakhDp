run from solution
dotnet-ef migrations add Init -p src/Infrastructure/Infrastructure.csproj -s src/Web/Web.csproj -c ApplicationDbContext -v -o Data/Migrations
dotnet-ef database update -p src/Infrastructure/Infrastructure.csproj -s src/Web/Web.csproj -c ApplicationDbContext -v 
