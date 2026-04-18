using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.Json;

namespace ArtsakhApp.Infrastructure.Data;

public static class InitialiserExtensions
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();

        await initialiser.InitialiseAsync();

        await initialiser.SeedAsync();
    }
}

public class ApplicationDbContextInitialiser
{
    private readonly ILogger<ApplicationDbContextInitialiser> _logger;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ApplicationDbContextInitialiser(ILogger<ApplicationDbContextInitialiser> logger, ApplicationDbContext context, UserManager<User> userManager, RoleManager<IdentityRole> roleManager)
    {
        _logger = logger;
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }
    public async Task InitialiseAsync()
    {
        try
        {
            var missingMigrations = await _context.Database.GetPendingMigrationsAsync();

            if (missingMigrations.Any())
            {
                await _context.Database.MigrateAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while initialising the database.");
            throw;
        }
    }

    public async Task SeedAsync()
    {
        try
        {
            await TrySeedAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
        }
    }

    public async Task TrySeedAsync()
    {
        await SeedRolesAsync();

        var administratorRole = new IdentityRole(Roles.SuperAdmin);

        if (_roleManager.Roles.All(r => r.Name != administratorRole.Name))
        {
            await _roleManager.CreateAsync(administratorRole);
        }

        var administrator = new User 
        { 
            UserName = "superadmin",
            Email = "superadmin@localhost", 
            PhoneNumberConfirmed = true, 
            EmailConfirmed = true 
        };

        if (_userManager.Users.All(u => u.UserName != administrator.UserName))
        {
            await _userManager.CreateAsync(administrator, "_Aa123456");
            if (!string.IsNullOrWhiteSpace(administratorRole.Name))
            {
                await _userManager.AddToRolesAsync(administrator, [administratorRole.Name]);
            }
        }

        await SeedTerritoriesAsync();
    }

    private async Task SeedRolesAsync()
    {
        await RenameViewerRoleAsync();
        await RenameUserRoleAsync();

        var allRoles = new[]
        {
            Roles.Admin,
            Roles.Coordinator,
            Roles.Operator,
            Roles.Customer,
            Roles.Secretary
        };

        foreach (var roleName in allRoles)
        {
            if (!_roleManager.Roles.Any(r => r.Name == roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    private async Task RenameViewerRoleAsync()
    {
        var viewerRole = await _roleManager.FindByNameAsync("Viewer");
        if (viewerRole != null)
        {
            viewerRole.Name = Roles.Secretary;
            viewerRole.NormalizedName = Roles.Secretary.ToUpper();

            var result = await _roleManager.UpdateAsync(viewerRole);
            if (!result.Succeeded)
            {
                throw new Exception("Failed to rename role: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private async Task RenameUserRoleAsync()
    {
        var viewerRole = await _roleManager.FindByNameAsync("User");
        if (viewerRole != null)
        {
            viewerRole.Name = Roles.Customer;
            viewerRole.NormalizedName = Roles.Customer.ToUpper();

            var result = await _roleManager.UpdateAsync(viewerRole);
            if (!result.Succeeded)
            {
                throw new Exception("Failed to rename role: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private async Task SeedTerritoriesAsync()
    {
        var existingRepublics = await _context.Republics
            .Include(r => r.RepublicContents)
            .ToListAsync();

        if (existingRepublics.Any())
            return;

        var artsakh = existingRepublics.SingleOrDefault(r => r.RepublicType == RepublicType.Artsakh);
        var armenia = existingRepublics.SingleOrDefault(r => r.RepublicType == RepublicType.Armenia);

        var artsakhContents = new[]
        {
            new RepublicContent { Name = "Արցախի Հանրապետություն", Language = Language.Hy },
            new RepublicContent { Name = "Republic of Artsakh", Language = Language.En },
            new RepublicContent { Name = "Республика Арцах", Language = Language.Ru }
        };

        var armeniaContents = new[]
        {
            new RepublicContent { Name = "Հայաստանի Հանրապետություն", Language = Language.Hy },
            new RepublicContent { Name = "Republic of Armenia", Language = Language.En },
            new RepublicContent { Name = "Республика Армения", Language = Language.Ru }
        };

        if (artsakh == null)
        {
            artsakh = new Republic
            {
                RepublicType = RepublicType.Artsakh,
                RepublicContents = artsakhContents.ToList()
            };

            _context.Republics.Add(artsakh);
        }
        else
        {
            EnsureRepublicContents(artsakh, artsakhContents);
        }

        if (armenia == null)
        {
            armenia = new Republic
            {
                RepublicType = RepublicType.Armenia,
                RepublicContents = armeniaContents.ToList()
            };

            _context.Republics.Add(armenia);
        }
        else
        {
            EnsureRepublicContents(armenia, armeniaContents);
        }

        await _context.SaveChangesAsync();

        if (!await _context.Provinces.AnyAsync(p => p.RepublicId == artsakh.Id))
        {
            var artsakhTerritories = await LoadTerritorySeedItemsAsync("ArtsakhTerritories.json");
            await SeedProvincesAndCommunitiesAsync(artsakh, artsakhTerritories);
        }

        if (!await _context.Provinces.AnyAsync(p => p.RepublicId == armenia.Id))
        {
            var armeniaTerritories = await LoadTerritorySeedItemsAsync("ArmeniaTerritories.json");
            await SeedProvincesAndCommunitiesAsync(armenia, armeniaTerritories);
        }
    }

    private static void EnsureRepublicContents(Republic republic, IEnumerable<RepublicContent> expectedContents)
    {
        if (republic.RepublicContents == null)
        {
            republic.RepublicContents = new List<RepublicContent>();
        }

        foreach (var expectedContent in expectedContents)
        {
            if (!republic.RepublicContents.Any(c => c.Language == expectedContent.Language))
            {
                republic.RepublicContents.Add(new RepublicContent
                {
                    Language = expectedContent.Language,
                    Name = expectedContent.Name
                });
            }
        }
    }

    private async Task<IEnumerable<TerritorySeedItem>> LoadTerritorySeedItemsAsync(string fileName)
    {
        var seedFilePath = GetSeedDataPath(fileName);
        if (!File.Exists(seedFilePath))
        {
            throw new FileNotFoundException($"Seed file not found: {seedFilePath}");
        }

        var json = await File.ReadAllTextAsync(seedFilePath);
        return JsonSerializer.Deserialize<IEnumerable<TerritorySeedItem>>(json, _jsonOptions)
               ?? Array.Empty<TerritorySeedItem>();
    }

    private string GetSeedDataPath(string fileName)
    {
        var candidatePaths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "SeedData", fileName),
            Path.Combine(AppContext.BaseDirectory, "..", "SeedData", fileName)
        };

        foreach (var path in candidatePaths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException($"Seed file not found: {Path.Combine(AppContext.BaseDirectory, "SeedData", fileName)}");
    }

    private async Task SeedProvincesAndCommunitiesAsync(Republic republic, IEnumerable<TerritorySeedItem> territories)
    {
        var provinceItems = territories.Select(territory => new ProvinceItem
        {
            Territory = territory,
            Province = new Province
            {
                RepublicId = republic.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = territory.Names.Hy?.Trim() ?? string.Empty, Language = Language.Hy },
                    new ProvinceContent { Name = territory.Names.En?.Trim() ?? string.Empty, Language = Language.En },
                    new ProvinceContent { Name = territory.Names.Ru?.Trim() ?? string.Empty, Language = Language.Ru }
                }
            }
        }).ToList();

        _context.Provinces.AddRange(provinceItems.Select(pi => pi.Province));
        await _context.SaveChangesAsync();

        var communities = new List<Community>();
        foreach (var item in provinceItems)
        {
            foreach (var communityItem in item.Territory.Communities)
            {
                communities.Add(new Community
                {
                    ProvinceId = item.Province.Id,
                    CommunityType = communityItem.Type?.Equals("City", StringComparison.OrdinalIgnoreCase) == true ? CommunityType.City : CommunityType.Village,
                    CommunityContents = new List<CommunityContent>
                    {
                        new CommunityContent { Name = communityItem.Names.Hy?.Trim() ?? string.Empty, Language = Language.Hy },
                        new CommunityContent { Name = communityItem.Names.En?.Trim() ?? string.Empty, Language = Language.En },
                        new CommunityContent { Name = communityItem.Names.Ru?.Trim() ?? string.Empty, Language = Language.Ru }
                    }
                });
            }
        }

        _context.Communities.AddRange(communities);
        await _context.SaveChangesAsync();
    }

    private sealed record TerritorySeedItem
    {
        public TerritoryNames Names { get; set; }
        public List<TerritoryCommunitySeedItem> Communities { get; set; }
    }

    private sealed record TerritoryNames
    {
        public string Hy { get; set; }
        public string En { get; set; }
        public string Ru { get; set; }
    }

    private sealed record TerritoryCommunitySeedItem
    {
        public string Type { get; set; }
        public TerritoryNames Names { get; set; }
    }

    private sealed record ProvinceItem
    {
        public TerritorySeedItem Territory { get; init; }
        public Province Province { get; init; }
    }
}

