using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PersonFiles;

namespace ArtsakhApp.Application.People;
public partial class PersonService(
    IApplicationDbContext context,
    IAddressService addressService,
    IPersonFileService personFileService,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper) : IPersonService;
