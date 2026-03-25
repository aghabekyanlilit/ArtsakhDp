using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.PersonFiles;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.People.Commands;
public partial class PersonCommandService(
    IApplicationDbContext context,
    IAddressService addressService,
    IPersonFileService personFileService,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService,
    IPermissionCheckerService permissionCheckerService,
    IVerificationManager verificationManager,
    ICodeGenerator codeGenerator,
    IActionHistoryService actionHistoryService) : IPersonCommandService
{
}
