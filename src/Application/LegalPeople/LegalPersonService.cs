using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.LegalPeople;
public partial class LegalPersonService(
    IApplicationDbContext context,
    IAddressService addressService,
    IAssetCoOwnershipService assetCoOwnershipService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService,
    ICodeGenerator codeGenerator,
    IVerificationManager verificationManager,
    IActionHistoryService actionHistoryService) : ILegalPersonService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));
}
