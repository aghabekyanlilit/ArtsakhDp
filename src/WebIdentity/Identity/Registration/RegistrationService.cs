using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Identity.Registration.Models;
using ArtsakhApp.Application.People;
using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.WebIdentity.Identity.Registration;

public class RegistrationService(
    IPersonService personService,
    IApplicationDbContext context,
    UserManager<User> userManager) : IRegistrationService
{
    public async Task<string> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var personId = await personService.StartPersonProfileAsync(request, cancellationToken);

        var user = new User()
        {
            Id = Guid.NewGuid().ToString(),
            Email = request.Email,
            UserName = request.PhoneNumber.Replace(" ", ""),
            PhoneNumber = request.PhoneNumber,
            PersonId = personId,
        };

        var userCreationResult = await userManager.CreateAsync(user, request.Password);
        if (!userCreationResult.Succeeded)
        {
            await context.RollbackTransactionAsync();
            throw new InvalidOperationException("Registration failed.");
        }

        await context.CommitTransactionAsync();

        return user.Id;
    }
}
