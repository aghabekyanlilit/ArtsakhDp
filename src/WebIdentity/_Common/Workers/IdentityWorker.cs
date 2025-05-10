using ArtsakhApp.Infrastructure.Data;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace ArtsakhApp.WebIdentity._Common.Workers;

public class IdentityWorker : IHostedService
{
    private readonly IServiceProvider _serviceProvider;

    public IdentityWorker(IServiceProvider serviceProvider)
        => _serviceProvider = serviceProvider;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var serviceScope = _serviceProvider.CreateAsyncScope();

        var context = serviceScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var configuration = serviceScope.ServiceProvider.GetRequiredService<IConfiguration>();
        await context.Database.EnsureCreatedAsync(cancellationToken);

        var applicationManager = serviceScope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        var scopeManager = serviceScope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();

        var webClient = configuration["Identity:WebClient"]!;
        var resourceClient = configuration["Identity:ResourceClient"]!;
        var resourceClientSecret = configuration["Identity:ResourceClientSecret"]!;
        var identityScope = configuration["Identity:Scope"]!;

        if (await applicationManager.FindByClientIdAsync(webClient, cancellationToken) == null)
        {
            await applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = webClient,
                DisplayName = $"{webClient} Client",
                ConsentType = ConsentTypes.Implicit,
                RedirectUris =
                {
                    new Uri("https://localhost:5003"),
                    new Uri("http://localhost:5002"),
                    new Uri("http://localhost:5000"),
                    new Uri("https://localhost:5001"),
                    new Uri("https://localhost:44448"),
                    new Uri("https://localhost:44447"),
                    new Uri("https://localhost:6001"),
                },
                PostLogoutRedirectUris =
                {
                    new Uri("https://localhost:5003"),
                    new Uri("http://localhost:5002"),
                    new Uri("http://localhost:5000"),
                    new Uri("https://localhost:5001"),
                    new Uri("https://localhost:6001"),
                    new Uri("https://localhost:44448"),
                    new Uri("https://localhost:44447"),
                },
                Permissions =
                {
                    Permissions.Endpoints.Authorization,
                    Permissions.Endpoints.Token,
                    Permissions.Endpoints.EndSession,
                    //
                    Permissions.GrantTypes.AuthorizationCode,
                    Permissions.GrantTypes.RefreshToken,
                    //
                    Permissions.ResponseTypes.Code,
                    //
                    Permissions.Scopes.Email,
                    Permissions.Scopes.Profile,
                    Permissions.Scopes.Roles,
                    Permissions.Prefixes.Scope + identityScope,
                },
                Requirements = { Requirements.Features.ProofKeyForCodeExchange }
            }, cancellationToken);
        }

        if (await applicationManager.FindByClientIdAsync(resourceClient, cancellationToken) == null)
        {
            await applicationManager.CreateAsync(
                new OpenIddictApplicationDescriptor
                {
                    ClientId = resourceClient,
                    ClientSecret = resourceClientSecret,
                    Permissions = { Permissions.Endpoints.Introspection }
                }, cancellationToken);
        }

        if (await scopeManager.FindByNameAsync(identityScope, cancellationToken) == null)
        {
            await scopeManager.CreateAsync(
                new OpenIddictScopeDescriptor
                {
                    DisplayName = "Resource API access",
                    Name = identityScope,
                    Resources = { resourceClient }
                }, cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
