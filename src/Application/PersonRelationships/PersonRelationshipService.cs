using System;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Commands;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Queries;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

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

