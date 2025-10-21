using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.PersonFiles;

namespace ArtsakhApp.Application.People;
public partial class PersonService(
    IApplicationDbContext context,
    IAddressService addressService,
    IPersonFileService personFileService,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService,
    IVerificationManager verificationManager,
    ICodeGenerator codeGenerator,
    IActionHistoryService actionHistoryService) : IPersonService;
