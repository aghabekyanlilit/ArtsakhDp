using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.Common.Models;
using Microsoft.AspNetCore.Identity;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Mappings;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.WebIdentity.Users.Models;
using ArtsakhApp.WebIdentity.Users.Responses;

namespace ArtsakhApp.WebIdentity.Users;

public class UserService(
    UserManager<User> userManager,
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IPersonService personService) : IUserService
{
    public async Task CompleteUserProfileAsync(
       PersonExtendedRequest request,
       List<CreateFileMetadataRequest> createFileRequests,
       CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == currentUserService.Id, cancellationToken) ?? throw new NotFoundException(nameof(User));

        await personService.CompletePersonProfileAsync(request, createFileRequests, cancellationToken);

        user.RegistrationStatus = RegistrationStatus.Completed;

        await context.CommitTransactionAsync();
    }

    
}
