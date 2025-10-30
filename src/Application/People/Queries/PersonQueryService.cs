using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.PermissionChecker;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService) : IPersonQueryService;
