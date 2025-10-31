using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Commands;
using ArtsakhApp.Application.People.Queries;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService(
    IApplicationDbContext context,
    IPersonCommandService personCommandService,
    IPersonQueryService personQueryService,
    ICurrentUserService currentUserService,
    IPermissionCheckerService permissionCheckerService,
    IActionHistoryService actionHistoryService) : IPersonRelationshipService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));
}

