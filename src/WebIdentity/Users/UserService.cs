using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.People.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application._Common.Exceptions;

namespace ArtsakhApp.WebIdentity.Users;

public class UserService(
    UserManager<User> userManager,
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IPersonService personService) : IUserService
{
    public async Task CompleteUserProfileAsync(
       PersonExtendedCommand request,
       List<CreateFileMetadataCommand> createFileRequests,
       CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == currentUserService.Id, cancellationToken) ?? throw new NotFoundException(nameof(User));

        if (user.PersonId == null)
            throw new RestApiResponseException("User does not have a person profile associated.");

        await personService.CompletePersonProfileAsync(
            user.PersonId.Value, request, createFileRequests, cancellationToken);

        user.RegistrationStatus = RegistrationStatus.Completed;

        await context.CommitTransactionAsync();
    }
}
