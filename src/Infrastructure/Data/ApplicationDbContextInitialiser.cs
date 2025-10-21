using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
        if (_context.Republics.Any()) return;

        var artsakh = new Republic
        {
            RepublicType = RepublicType.Artsakh,
            RepublicContents = new List<RepublicContent>
            {
                new RepublicContent { Name = "Արցախի Հանրապետություն", Language = Language.Hy },
                new RepublicContent { Name = "Republic of Artsakh", Language = Language.En },
                new RepublicContent { Name = "Республика Арцах", Language = Language.Ru }
            }
        };

        var armenia = new Republic
        {
            RepublicType = RepublicType.Armenia,
            RepublicContents = new List<RepublicContent>
            {
                new RepublicContent { Name = "Հայաստանի Հանրապետություն", Language = Language.Hy },
                new RepublicContent { Name = "Republic of Armenia", Language = Language.En },
                new RepublicContent { Name = "Республика Армения", Language = Language.Ru }
            }
        };

        _context.Republics.AddRange(artsakh, armenia);
        await _context.SaveChangesAsync();

        var artsakhProvinces = new List<Province>
        {
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Ստեփանակերտ քաղաք", Language = Language.Hy },
                    new ProvinceContent { Name = "Stepanakert city", Language = Language.En },
                    new ProvinceContent { Name = "Город Степанакерт", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Ասկերանի շրջան", Language = Language.Hy },
                    new ProvinceContent { Name = "Askeran region", Language = Language.En },
                    new ProvinceContent { Name = "Аскеранская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Հադրութի շրջան", Language = Language.Hy },
                    new ProvinceContent { Name = "Hadrut region", Language = Language.En },
                    new ProvinceContent { Name = "Гадрутская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Մարտակերտի շրջան", Language = Language.Hy },
                    new ProvinceContent { Name = "Martakert region", Language = Language.En },
                    new ProvinceContent { Name = "Мартакертская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Մարտունու շրջան", Language = Language.Hy },
                    new ProvinceContent { Name = "Martuni region", Language = Language.En },
                    new ProvinceContent { Name = "Мартунинская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Շահումյանի շրջան", Language = Language.Hy },
                    new ProvinceContent { Name = "Shahumyan region", Language = Language.En },
                    new ProvinceContent { Name = "Шаумянская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Շուշիի շրջան", Language = Language.Hy },
                    new ProvinceContent { Name = "Shushi region", Language = Language.En },
                    new ProvinceContent { Name = "Шушинская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = artsakh.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Քաշաթաղի շրջան", Language = Language.Hy },
                    new ProvinceContent { Name = "Qashatagh region", Language = Language.En },
                    new ProvinceContent { Name = "Кашатагская область", Language = Language.Ru }
                }
            }
        };

        var armeniaProvinces = new List<Province>
        {
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Արագածոտնի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Aragatsotn region", Language = Language.En },
                    new ProvinceContent { Name = "Арагацотнская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Արարատի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Ararat region", Language = Language.En },
                    new ProvinceContent { Name = "Араратская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Արմավիրի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Armavir region", Language = Language.En },
                    new ProvinceContent { Name = "Армавирская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Գեղարքունիքի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Gegharkunik region", Language = Language.En },
                    new ProvinceContent { Name = "Гегаркуникская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Լոռու մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Lori region", Language = Language.En },
                    new ProvinceContent { Name = "Лорийская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Կոտայքի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Kotayk region", Language = Language.En },
                    new ProvinceContent { Name = "Котайкская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Շիրակի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Shirak region", Language = Language.En },
                    new ProvinceContent { Name = "Ширакская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Սյունիքի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Syunik region", Language = Language.En },
                    new ProvinceContent { Name = "Сюникская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Վայոց Ձորի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Vayots Dzor region", Language = Language.En },
                    new ProvinceContent { Name = "Вайоцдзорская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Տավուշի մարզ", Language = Language.Hy },
                    new ProvinceContent { Name = "Tavush region", Language = Language.En },
                    new ProvinceContent { Name = "Тавушская область", Language = Language.Ru }
                }
            },
            new Province
            {
                RepublicId = armenia.Id,
                ProvinceContents = new List<ProvinceContent>
                {
                    new ProvinceContent { Name = "Երևան քաղաք", Language = Language.Hy },
                    new ProvinceContent { Name = "Yerevan city", Language = Language.En },
                    new ProvinceContent { Name = "Город Ереван", Language = Language.Ru }
                }
            }
        };

        _context.Provinces.AddRange(artsakhProvinces);
        _context.Provinces.AddRange(armeniaProvinces);

        await _context.SaveChangesAsync();

        var stepanakert = artsakhProvinces[0];
        var askeran = artsakhProvinces[1];

        var artsakhCommunities = new List<Community>
        {
            new Community
            {
                ProvinceId = stepanakert.Id,
                CommunityType = CommunityType.City,
                CommunityContents = new List<CommunityContent>
                {
                    new CommunityContent { Name = "Ստեփանակերտ", Language = Language.Hy },
                    new CommunityContent { Name = "Stepanakert", Language = Language.En },
                    new CommunityContent { Name = "Степанакерт", Language = Language.Ru }
                }
            },
            new Community
            {
                ProvinceId = askeran.Id,
                CommunityType = CommunityType.City,
                CommunityContents = new List<CommunityContent>
                {
                    new CommunityContent { Name = "Ասկերան", Language = Language.Hy },
                    new CommunityContent { Name = "Askeran", Language = Language.En },
                    new CommunityContent { Name = "Аскеран", Language = Language.Ru }
                }
            }
        };

        var yerevanProvince = armeniaProvinces.First(p => p.ProvinceContents.Any(pc => pc.Name == "Երևան քաղաք"));

        var armeniaCommunities = new List<Community>
        {
            new Community
            {
                ProvinceId = yerevanProvince.Id,
                CommunityType = CommunityType.City,
                CommunityContents = new List<CommunityContent>
                {
                    new CommunityContent { Name = "Աջափնյակ", Language = Language.Hy },
                    new CommunityContent { Name = "Ajapnyak", Language = Language.En },
                    new CommunityContent { Name = "Аджапняк", Language = Language.Ru }
                }
            },
            new Community
            {
                ProvinceId = yerevanProvince.Id,
                CommunityType = CommunityType.City,
                CommunityContents = new List<CommunityContent>
                {
                    new CommunityContent { Name = "Կենտրոն", Language = Language.Hy },
                    new CommunityContent { Name = "Kentron", Language = Language.En },
                    new CommunityContent { Name = "Кентрон", Language = Language.Ru }
                }
            }
        };

        _context.Communities.AddRange(artsakhCommunities);
        _context.Communities.AddRange(armeniaCommunities);

        await _context.SaveChangesAsync();
    }
}
