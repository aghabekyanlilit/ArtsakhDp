using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Application.LegalPersonFiles;
using ArtsakhApp.Application.LegalPersonFiles.Models.Commands;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public class LegalPersonService(
    IApplicationDbContext context,
    IAddressService addressService,
    ILegalPersonFileService legalPersonFileService,
    IAssetCoOwnershipService assetCoOwnershipService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService,
    IVerificationStatusHistoryService verificationStatusHistoryService,
    ICodeGenerator codeGenerator) : ILegalPersonService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Guid> CreateAsync(CreateLegalPersonCommand request, CancellationToken cancellationToken)
    {
        //var uploadedFileIdsMap = new Dictionary<LegalPersonFileType, List<Guid>>();

        try
        {
            //if (request.RegistrationCertificatesFileRequests != null && request.RegistrationCertificatesFileRequests.Count > 0)
            //{
            //    uploadedFileIdsMap[LegalPersonFileType.RegistrationCertificate] =
            //        await fileMetadataService.CreateFileMetadataEntriesAsync(request.RegistrationCertificatesFileRequests, cancellationToken);
            //}

            //if (request.RegistryExtractsFileRequests != null && request.RegistryExtractsFileRequests.Count > 0)
            //{
            //    uploadedFileIdsMap[LegalPersonFileType.RegistryExtract] =
            //        await fileMetadataService.CreateFileMetadataEntriesAsync(request.RegistryExtractsFileRequests, cancellationToken);
            //}

            await context.BeginTransactionAsync();

            var personExists = await context.People
                 .AsNoTracking()
                 .AnyAsync(x => x.Id == CurrentPersonId && x.VerificationStatus == VerificationStatus.Approved, cancellationToken);

            if (!personExists)
                throw new RestApiResponseException("Person is not approved.");

            var addressId = await addressService.UpsertAddressAsync(request.Address, cancellationToken);
            var registrationDate = DateTime.TryParse(request.RegistrationDate, out var dt) ? dt : (DateTime?)null;

            var legalPerson = new LegalPerson
            {
                PersonId = CurrentPersonId,
                Name = request.Name,
                TaxNumber = request.TaxNumber,
                OrganizationType = request.OrganizationType,
                RegistrationNumber = request.RegistrationNumber,
                RegistrationDate = registrationDate,
                AddressId = addressId,
                OwnershipPercentage = request.OwnershipPercentage,
                LastYearTurnover = request.LastYearTurnover,
                AssetsValue = request.AssetsValue,
                BusinessEstimatedValue = request.BusinessEstimatedValue,
                HasCertificateFiles = request.HasCertificateFiles,
                HasRegistryExtractFiles = request.HasRegistryExtractFiles,
                VerificationStatus = VerificationStatus.Pending,
                Code = await codeGenerator.GenerateNextCodeAsync<LegalPerson>()
            };

            await context.LegalPeople.AddAsync(legalPerson, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwners?.Count > 0)
            {
                await HandleCoOwnershipsAsync(legalPerson, request.CoOwners, cancellationToken);
            }

            //foreach (var (fileType, fileIds) in uploadedFileIdsMap)
            //{
            //    await HandleFilesAsync(legalPerson, fileIds, fileType, cancellationToken);
            //}

            await context.CommitTransactionAsync();
            return legalPerson.Id;
        }
        catch (Exception ex)
        {
            //var ids = uploadedFileIdsMap.Values.SelectMany(ids => ids);

            //foreach (var id in ids)
            //{
            //    await fileMetadataService.DeleteFileMetadataAsync(id, cancellationToken);
            //}

            throw new RestApiResponseException($"Error while creating legal person: {ex.Message}");
        }
    }

    public async Task UpdateAsync(UpdateLegalPersonCommand request, CancellationToken cancellationToken)
    {
        //var uploadedFileIdsMap = new Dictionary<LegalPersonFileType, List<Guid>>();

        //bool hasDeletedFiles = request.DeletedFileMetadataIds?.Count > 0;

        try
        {
            //if (request.RegistrationCertificatesFileRequests != null && request.RegistrationCertificatesFileRequests.Count > 0)
            //{
            //    uploadedFileIdsMap[LegalPersonFileType.RegistrationCertificate] =
            //        await fileMetadataService.CreateFileMetadataEntriesAsync(request.RegistrationCertificatesFileRequests, cancellationToken);
            //}

            //if (request.RegistryExtractsFileRequests != null && request.RegistryExtractsFileRequests.Count > 0)
            //{
            //    uploadedFileIdsMap[LegalPersonFileType.RegistryExtract] =
            //        await fileMetadataService.CreateFileMetadataEntriesAsync(request.RegistryExtractsFileRequests, cancellationToken);
            //}

            await context.BeginTransactionAsync();

            var legalPerson = await context.LegalPeople
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(LegalPerson));

            var currentPersonId = currentUserService.PersonId;

            bool hasEditPermission = false;

            if (!currentUserService.IsInRole(Roles.SuperAdmin) && currentPersonId != null && legalPerson.PersonId == currentPersonId)
            {
                hasEditPermission = legalPerson.VerificationStatus is VerificationStatus.None or VerificationStatus.Pending;
            }

            if (!hasEditPermission)
            {
                await permissionCheckerService.EnsureHasPermissionAsync(
                    InformationType.LegalPerson,
                    ActionType.Edit,
                    cancellationToken);
            }

            await UpdateLegalPersonDetailsAsync(request, legalPerson, cancellationToken);

            if (request.Address != null)
            {
                await addressService.UpsertAddressAsync(request.Address, cancellationToken);
            }

            if (request.CoOwners != null)
            {
                var updateAssetCoOwnershipRequest = new UpsertAssetCoOwnershipWithPercentageCommand
                {
                    AssetId = legalPerson.Id,
                    AssetType = AssetType.LegalPerson,
                    CoOwners = request.CoOwners
                };
                await assetCoOwnershipService.UpdateAssetCoOwnershipsWithPercentagesAsync(updateAssetCoOwnershipRequest, cancellationToken);
            }

            //if (hasDeletedFiles)
            //{
            //    await DeleteFilesAsync(request.Id, request.DeletedFileMetadataIds ?? [], cancellationToken);
            //}

            //foreach (var (fileType, fileIds) in uploadedFileIdsMap)
            //{
            //    await HandleFilesAsync(legalPerson, fileIds, fileType, cancellationToken);
            //}

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            //var ids = uploadedFileIdsMap.Values.SelectMany(ids => ids);

            //foreach (var id in ids)
            //{
            //    await fileMetadataService.DeleteFileMetadataAsync(id, cancellationToken);
            //}

            throw new RestApiResponseException($"Error while creating legal person: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(LegalPerson legalPerson, List<CoOwnerWithPercentage> coOwners, CancellationToken cancellationToken)
    {
        var existingCount = await context.AssetCoOwnerships
            .CountAsync(x => x.AssetId == legalPerson.Id && x.AssetType == AssetType.Building, cancellationToken);

        var total = existingCount + coOwners.Count;
        if (total > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a co-owner.");

        var createAssetCoOwnershipRequest = new UpsertAssetCoOwnershipWithPercentageCommand
        {
            AssetId = legalPerson.Id,
            AssetType = AssetType.LegalPerson,
            CoOwners = coOwners,
        };

        await assetCoOwnershipService.CreateAssetCoOwnershipsWithPercentagesAsync(createAssetCoOwnershipRequest, cancellationToken);
    }

    private async Task HandleFilesAsync(LegalPerson legalPerson, List<Guid> fileMetadataIds, LegalPersonFileType fileType, CancellationToken cancellationToken)
    {
        var createLegalPersonFilesRequest = new CreateLegalPersonFilesCommand
        {
            LegalPersonId = legalPerson.Id,
            FileMetadataIds = fileMetadataIds,
            FileType = fileType
        };

        await legalPersonFileService.CreateLegalPersonFilesAsync(createLegalPersonFilesRequest, cancellationToken);
    }

    private async Task UpdateLegalPersonDetailsAsync(UpdateLegalPersonCommand request, LegalPerson legalPerson, CancellationToken cancellationToken)
    {
        var registrationDate = DateTime.TryParse(request.RegistrationDate, out var dt) ? dt : (DateTime?)null;

        legalPerson.Name = request.Name;
        legalPerson.TaxNumber = request.TaxNumber;
        legalPerson.OrganizationType = request.OrganizationType;
        legalPerson.RegistrationNumber = request.RegistrationNumber;
        legalPerson.RegistrationDate = registrationDate;
        legalPerson.OwnershipPercentage = request.OwnershipPercentage;
        legalPerson.LastYearTurnover = request.LastYearTurnover;
        legalPerson.AssetsValue = request.AssetsValue;
        legalPerson.BusinessEstimatedValue = request.BusinessEstimatedValue;
        legalPerson.HasCertificateFiles = request.HasCertificateFiles;
        legalPerson.HasRegistryExtractFiles = request.HasRegistryExtractFiles;

        context.LegalPeople.Update(legalPerson);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task DeleteFilesAsync(Guid legalPersonId, List<Guid> deletedFileIds, CancellationToken cancellationToken)
    {
        if (deletedFileIds?.Count > 0)
        {
            var deleteRequest = new DeleteLegalPersonFilesCommand
            {
                LegalPersonId = legalPersonId,
                FileMetadataIds = deletedFileIds
            };

            await legalPersonFileService.DeleteLegalPersonFilesAsync(deleteRequest, cancellationToken);
        }
    }

    public async Task<LegalPersonResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(language);

        var legalPerson = await context.LegalPeople
            .AsNoTracking()
            .Where(lp => lp.Id == id)
            .Select(lp => new
            {
                lp.Id,
                lp.Name,
                lp.TaxNumber,
                lp.OrganizationType,
                lp.RegistrationNumber,
                lp.RegistrationDate,
                lp.OwnershipPercentage,
                lp.LastYearTurnover,
                lp.AssetsValue,
                lp.BusinessEstimatedValue,
                lp.HasCertificateFiles,
                lp.HasRegistryExtractFiles,
                lp.VerificationStatus,
                OwnerTranslations = lp.Person.PersonTranslations,
                OwnerSocialCard = lp.Person.SocialCard,
                Address = lp.Address == null ? null : new AddressResponse
                {
                    Id = lp.AddressId,
                    RepublicId = lp.Address.RepublicId,
                    ProvinceId = lp.Address.ProvinceId,
                    CommunityId = lp.Address.CommunityId,
                    StreetAndNumber = lp.Address.StreetAndNumber,
                    RepublicName = lp.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),

                    ProvinceName = lp.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),

                    CommunityName = lp.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                },
                //Files = lp.LegalPersonFiles.Select(f => new
                //{
                //    f.FileType,
                //    f.FileMetadata.Filename,
                //    f.FileMetadata.Path,
                //    f.FileMetadata.FileSize,
                //    f.FileMetadata.Extenstion
                //}).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(LegalPerson));

        var coOwnersData = await context.AssetCoOwnerships
           .AsNoTracking()
           .Where(a => a.AssetId == id && a.AssetType == AssetType.LegalPerson)
           .Include(a => a.Person)
               .ThenInclude(p => p.PersonTranslations)
           .ToListAsync(cancellationToken);

        var coOwners = coOwnersData.Select(a => new CoOwnerResponse
        {
            Id = a.PersonId,
            FullName = TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.FirstName) + " " +
                       TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.LastName),
            SocialCard = a.Person.SocialCard,
            OwnershipPercentage = a.OwnershipPercentage
        }).ToList();
        //var registrationCertificateFiles = legalPerson.Files
        //    .Where(f => f.FileType == LegalPersonFileType.RegistrationCertificate)
        //    .Select(f => new FileMetadataResponse
        //    {
        //        Filename = f.Filename,
        //        Path = f.Path,
        //        FileSize = f.FileSize,
        //        Extenstion = f.Extenstion,
        //        CopyPath = $"{copyPath}/{f.Path}"
        //    }).ToList();

        //var registryExtractFiles = legalPerson.Files
        //    .Where(f => f.FileType == LegalPersonFileType.RegistryExtract)
        //    .Select(f => new FileMetadataResponse
        //    {
        //        Filename = f.Filename,
        //        Path = f.Path,
        //        FileSize = f.FileSize,
        //        Extenstion = f.Extenstion,
        //        CopyPath = $"{copyPath}/{f.Path}"
        //    }).ToList();

        return new LegalPersonResponse
        {
            Id = legalPerson.Id,
            Name = legalPerson.Name,
            TaxNumber = legalPerson.TaxNumber,
            OrganizationType = legalPerson.OrganizationType,
            RegistrationNumber = legalPerson.RegistrationNumber,
            RegistrationDate = legalPerson.RegistrationDate,
            OwnershipPercentage = legalPerson.OwnershipPercentage,
            LastYearTurnover = legalPerson.LastYearTurnover,
            AssetsValue = legalPerson.AssetsValue,
            BusinessEstimatedValue = legalPerson.BusinessEstimatedValue,
            Address = legalPerson.Address,
            HasCertificateFiles = legalPerson.HasCertificateFiles,
            HasRegistryExtractFiles = legalPerson.HasRegistryExtractFiles,
            VerificationStatus = legalPerson.VerificationStatus,
            OwnerFullName = TranslationHelper.GetLocalizedValue(legalPerson.OwnerTranslations, langCode, t => t.FirstName)
                        + " " +
                        TranslationHelper.GetLocalizedValue(legalPerson.OwnerTranslations, langCode, t => t.LastName),
            OwnerSocialCard = legalPerson.OwnerSocialCard,
            CoOwners = coOwners,
            //RegistrationCertificatesFiles = registrationCertificateFiles,
            //RegistryExtractsFiles = registryExtractFiles
        };
    }

    public async Task<PaginatedList<LegalPersonInfoResponse>> GetAllPaginatedAsync(
        GetPaginatedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var legalPeopleQueryable = context.LegalPeople
         .AsNoTracking()
         .Include(lp => lp.Person)
            .ThenInclude(p => p.PersonTranslations)
         .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.Name))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Name!.Contains(query.Name));

        if (!string.IsNullOrWhiteSpace(query.TaxNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.TaxNumber!.Contains(query.TaxNumber));

        if (query.OrganizationType.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.OrganizationType == query.OrganizationType.Value);

        if (!string.IsNullOrWhiteSpace(query.RegistrationNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationNumber!.Contains(query.RegistrationNumber));

        if (DateTime.TryParse(query.RegistrationDateStart, out var startDate))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationDate >= startDate.Date);

        if (DateTime.TryParse(query.RegistrationDateEnd, out var endDate))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationDate <= endDate.Date);

        if (query.MinOwnershipPercentage.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(x => x.OwnershipPercentage >= query.MinOwnershipPercentage.Value);

        if (query.MaxOwnershipPercentage.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(x => x.OwnershipPercentage <= query.MaxOwnershipPercentage.Value);

        if (query.RepublicId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Person.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Person.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Person.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Person.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        var assetType = AssetType.LegalPerson;

        var queryable = legalPeopleQueryable
            .OrderByDescending(b => b.Created)
            .Select(x => new
            {
                LegalPerson = x,
                Address = new AddressResponse
                {
                    Id = x.Address.Id,
                    RepublicName = x.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = x.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = x.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    StreetAndNumber = x.Address.StreetAndNumber
                },
                FirstCoOwnerSocialCard = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .FirstOrDefault(),
                AdditionalCoOwnerCount = Math.Max(
                    context.AssetCoOwnerships.Count(a => a.AssetId == x.Id && a.AssetType == assetType) - 1, 0)
            })
            .AsNoTracking();

        var list = await queryable.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new LegalPersonInfoResponse
        {
            Id = x.LegalPerson.Id,
            Code = x.LegalPerson.Code,
            Name = x.LegalPerson.Name,
            TaxNumber = x.LegalPerson.TaxNumber,
            OrganizationType = x.LegalPerson.OrganizationType,
            RegistrationNumber = x.LegalPerson.RegistrationNumber,
            RegistrationDate = x.LegalPerson.RegistrationDate,
            OwnershipPercentage = x.LegalPerson.OwnershipPercentage,
            LastYearTurnover = x.LegalPerson.LastYearTurnover,
            AssetsValue = x.LegalPerson.AssetsValue,
            BusinessEstimatedValue = x.LegalPerson.BusinessEstimatedValue,
            VerificationStatus = x.LegalPerson.VerificationStatus,
            HasCertificateFiles = x.LegalPerson.HasCertificateFiles,
            HasRegistryExtractFiles = x.LegalPerson.HasRegistryExtractFiles,
            Address = x.Address,
            OwnerFullName = TranslationHelper.GetLocalizedValue(x.LegalPerson.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(x.LegalPerson.Person.PersonTranslations, langCode, t => t.LastName),
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount,
        }).ToList();

        return new PaginatedList<LegalPersonInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task<List<LegalPersonResponse>> GetUserLegalPeopleAsync(GetUserLegalPeopleQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var currentPersonId = query.PersonId ?? CurrentPersonId;

        var legalPeopleData = await context.LegalPeople
            .AsNoTracking()
            .Where(b => b.PersonId == currentPersonId)
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Name,
                b.TaxNumber,
                b.OrganizationType,
                b.RegistrationNumber,
                b.RegistrationDate,
                b.OwnershipPercentage,
                b.LastYearTurnover,
                b.AssetsValue,
                b.BusinessEstimatedValue,
                b.HasCertificateFiles,
                b.HasRegistryExtractFiles,
                b.VerificationStatus,
                b.Code,
                Address = new
                {
                    b.Address.Id,
                    RepublicName = b.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = b.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = b.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    b.Address.StreetAndNumber
                },
                LegalPersonFiles = b.LegalPersonFiles.Select(f => new
                {
                    f.FileType,
                    FileMetadata = new
                    {
                        f.FileMetadata.Id,
                        f.FileMetadata.Filename,
                        f.FileMetadata.Path,
                        f.FileMetadata.FileSize,
                        f.FileMetadata.Extenstion
                    }
                }).ToList(),
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.LegalPerson)
                    .Select(a => new
                    {
                        a.Id,
                        a.PersonId,
                        a.OwnershipPercentage,
                        a.Person.SocialCard,
                        a.Person.PersonTranslations,
                        a.Person.Birthdate
                    }).ToList()
            })
            .ToListAsync(cancellationToken);

        var result = legalPeopleData.Select(b => new LegalPersonResponse
        {
            Id = b.Id,
            Name = b.Name,
            TaxNumber = b.TaxNumber,
            OrganizationType = b.OrganizationType,
            RegistrationNumber = b.RegistrationNumber,
            RegistrationDate = b.RegistrationDate,
            OwnershipPercentage = b.OwnershipPercentage,
            LastYearTurnover = b.LastYearTurnover,
            AssetsValue = b.AssetsValue,
            BusinessEstimatedValue = b.BusinessEstimatedValue,
            HasCertificateFiles = b.HasCertificateFiles,
            HasRegistryExtractFiles = b.HasRegistryExtractFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            Address = new AddressResponse
            {
                Id = b.Address.Id,
                RepublicName = b.Address.RepublicName,
                ProvinceName = b.Address.ProvinceName,
                CommunityName = b.Address.CommunityName,
                StreetAndNumber = b.Address.StreetAndNumber
            },
            // Uncomment and implement MapToFileMetadataResponse if needed
            // RegistrationCertificatesFiles = MapToFileMetadataResponse(
            //     b.LegalPersonFiles.Where(x => x.FileType == LegalPersonFileType.RegistrationCertificate).Select(x => x.FileMetadata),
            //     copyPath
            // ),
            // RegistryExtractsFiles = MapToFileMetadataResponse(
            //     b.LegalPersonFiles.Where(x => x.FileType == LegalPersonFileType.RegistryExtract).Select(x => x.FileMetadata),
            //     copyPath
            // ),
            CoOwners = b.CoOwners.Select(co => new CoOwnerResponse
            {
                Id = co.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                   TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName) + " " +
                   TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.MiddleName),
                SocialCard = co.SocialCard,
                OwnershipPercentage = co.OwnershipPercentage,
                Birthdate = co.Birthdate
            }).ToList()
        }).ToList();

        return result;
    }

    private static List<FileMetadataResponse> MapToFileMetadataResponse(IEnumerable<LegalPersonFile> files, string copyPath)
    {
        return [.. files.Select(x => new FileMetadataResponse
        {
            Id = x.FileMetadata.Id,
            Filename = x.FileMetadata.Filename,
            Path = x.FileMetadata.Path,
            FileSize = x.FileMetadata.FileSize,
            Extenstion = x.FileMetadata.Extenstion,
            CopyPath = $"{copyPath}/{x.FileMetadata.Path}"
        })];
    }

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        var legalPerson = await context.LegalPeople
           .FirstOrDefaultAsync(x => x.Id == request.EntityId, cancellationToken)
           ?? throw new NotFoundException(nameof(LegalPerson), request.EntityId);

        var oldStatus = legalPerson.VerificationStatus;

        var newStatus = request.NewStatus;

        bool isAdminOrCoordinator = currentUserService.IsInRole(Roles.Admin) ||
                                       currentUserService.IsInRole(Roles.Coordinator) ||
                                       currentUserService.IsInRole(Roles.SuperAdmin);

        if (!currentUserService.IsInRole(Roles.SuperAdmin))
        {
            bool requiresPermissionCheck = true;

            if (isAdminOrCoordinator && (oldStatus == VerificationStatus.Approved || oldStatus == VerificationStatus.Rejected)
                && (int)newStatus < (int)oldStatus)
            {
                requiresPermissionCheck = false;
            }

            if (requiresPermissionCheck)
            {
                if (newStatus == VerificationStatus.Rejected)
                {
                    if (oldStatus == VerificationStatus.Pending)
                        throw new RestApiResponseException("You cannot reject directly from Pending status.");

                    await permissionCheckerService.EnsureHasAllPermissionsAsync(
                            InformationType.LegalPerson,
                            new[] { oldStatus.ToRequiredActionType(), ActionType.Reject },
                            cancellationToken);
                }
                else
                {
                    var requiredActionType = oldStatus.GetRequiredActionType(newStatus);

                    await permissionCheckerService.EnsureHasPermissionAsync(
                        InformationType.LegalPerson,
                        requiredActionType,
                        cancellationToken);

                }
            }
        }
        else
        {
            if (newStatus == VerificationStatus.None)
            {
                throw new InvalidOperationException("Cannot set status to None.");
            }
        }

        VerificationStatusHelper.ValidateStatusTransition(oldStatus, newStatus, isAdminOrCoordinator);

        await verificationStatusHistoryService.LogStatusChangeAsync(
            legalPerson.Id,
            VerificationEntityType.LegalPerson,
            oldStatus,
            request.NewStatus,
            request.Comment,
            cancellationToken);

        legalPerson.VerificationStatus = request.NewStatus;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<CoOwnedLegalPersonResponse>> GetCoOwnedLegalPeopleAsync(
        GetCoOwnedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId ?? CurrentPersonId;

        var coOwnedLegalIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.LegalPerson)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (!coOwnedLegalIds.Any())
            return [];

        var legalPeopleData = await context.LegalPeople
            .AsNoTracking()
            .Where(b => coOwnedLegalIds.Contains(b.Id))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Name,
                b.TaxNumber,
                b.OrganizationType,
                b.RegistrationNumber,
                b.RegistrationDate,
                b.OwnershipPercentage,
                b.LastYearTurnover,
                b.AssetsValue,
                b.BusinessEstimatedValue,
                b.HasCertificateFiles,
                b.HasRegistryExtractFiles,
                b.VerificationStatus,
                OwnerId = b.PersonId,
                OwnerTranslations = b.Person.PersonTranslations,
                OwnerSocialCard = b.Person.SocialCard,
                Address = new
                {
                    b.Address.Id,
                    RepublicName = b.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = b.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = b.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    b.Address.StreetAndNumber
                },
                LegalPersonFiles = b.LegalPersonFiles.Select(f => new
                {
                    f.FileType,
                    FileMetadata = new
                    {
                        f.FileMetadata.Id,
                        f.FileMetadata.Filename,
                        f.FileMetadata.Path,
                        f.FileMetadata.FileSize,
                        f.FileMetadata.Extenstion
                    }
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedLegalIds.Contains(a.AssetId) && a.AssetType == AssetType.LegalPerson)
            .Select(a => new
            {
                a.PersonId,
                a.AssetId,
                a.OwnershipPercentage,
                a.Person.SocialCard,
                a.Person.PersonTranslations
            })
            .ToListAsync(cancellationToken);

        var coOwnersGrouped = coOwnersRaw
            .GroupBy(c => c.AssetId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(a => new CoOwnerResponse
                {
                    Id = a.PersonId,
                    FullName = TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.FirstName) + " " +
                               TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.LastName),
                    SocialCard = a.SocialCard,
                    OwnershipPercentage = a.OwnershipPercentage
                }).ToList()
            );

        return legalPeopleData.Select(b =>
        {
            var coOwners = coOwnersGrouped.TryGetValue(b.Id, out var value)
                ? value.ToList()
                : new List<CoOwnerResponse>();

            return new CoOwnedLegalPersonResponse
            {
                Id = b.Id,
                Name = b.Name,
                TaxNumber = b.TaxNumber,
                OrganizationType = b.OrganizationType,
                RegistrationNumber = b.RegistrationNumber,
                RegistrationDate = b.RegistrationDate,
                OwnershipPercentage = b.OwnershipPercentage,
                LastYearTurnover = b.LastYearTurnover,
                AssetsValue = b.AssetsValue,
                BusinessEstimatedValue = b.BusinessEstimatedValue,
                HasCertificateFiles = b.HasCertificateFiles,
                HasRegistryExtractFiles = b.HasRegistryExtractFiles,
                VerificationStatus = b.VerificationStatus,
                Address = new AddressResponse
                {
                    Id = b.Address.Id,
                    RepublicName = b.Address.RepublicName,
                    ProvinceName = b.Address.ProvinceName,
                    CommunityName = b.Address.CommunityName,
                    StreetAndNumber = b.Address.StreetAndNumber
                },
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId,
                    FullName = TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                               TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName),
                    SocialCard = b.OwnerSocialCard
                },
                CoOwners = coOwners
                // RegistrationCertificatesFiles = MapToFileMetadataResponse(
                //     b.LegalPersonFiles.Where(x => x.FileType == LegalPersonFileType.RegistrationCertificate).Select(x => x.FileMetadata),
                //     copyPath
                // ),
                // RegistryExtractsFiles = MapToFileMetadataResponse(
                //     b.LegalPersonFiles.Where(x => x.FileType == LegalPersonFileType.RegistryExtract).Select(x => x.FileMetadata),
                //     copyPath
                // )
            };
        }).ToList();
    }


    public async Task<List<LegalPersonResponse>> GetFamilyLegalPeopleAsync(
        GetFamilyLegalPeopleQuery query, 
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var familyIds = await context.PersonRelationships
         .AsNoTracking()
         .Where(r => r.FromPersonId == query.HeadPersonId)
         .Select(r => r.ToPersonId)
         .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var legalPeopleData = await context.LegalPeople
            .AsNoTracking()
            .Where(b => familyIds.Contains(b.PersonId))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Name,
                b.TaxNumber,
                b.OrganizationType,
                b.RegistrationNumber,
                b.RegistrationDate,
                b.OwnershipPercentage,
                b.LastYearTurnover,
                b.AssetsValue,
                b.BusinessEstimatedValue,
                b.HasCertificateFiles,
                b.HasRegistryExtractFiles,
                b.VerificationStatus,
                b.Person.PersonTranslations,
                b.Code,
                Address = new
                {
                    b.Address.Id,
                    RepublicName = b.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = b.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = b.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    b.Address.StreetAndNumber
                },
                //LegalPersonFiles = b.LegalPersonFiles.Select(f => new
                //{
                //    f.FileType,
                //    FileMetadata = new
                //    {
                //        f.FileMetadata.Id,
                //        f.FileMetadata.Filename,
                //        f.FileMetadata.Path,
                //        f.FileMetadata.FileSize,
                //        f.FileMetadata.Extenstion
                //    }
                //}).ToList(),
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.LegalPerson)
                    .Select(a => new
                    {
                        a.Id,
                        a.PersonId,
                        a.OwnershipPercentage,
                        a.Person.SocialCard,
                        PersonTranslations = a.Person.PersonTranslations
                    }).ToList()
            })
            .ToListAsync(cancellationToken);

        var result = legalPeopleData.Select(b => new LegalPersonResponse
        {
            Id = b.Id,
            Name = b.Name,
            TaxNumber = b.TaxNumber,
            OrganizationType = b.OrganizationType,
            RegistrationNumber = b.RegistrationNumber,
            RegistrationDate = b.RegistrationDate,
            OwnershipPercentage = b.OwnershipPercentage,
            LastYearTurnover = b.LastYearTurnover,
            AssetsValue = b.AssetsValue,
            BusinessEstimatedValue = b.BusinessEstimatedValue,
            HasCertificateFiles = b.HasCertificateFiles,
            HasRegistryExtractFiles = b.HasRegistryExtractFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            Address = new AddressResponse
            {
                Id = b.Address.Id,
                RepublicName = b.Address.RepublicName,
                ProvinceName = b.Address.ProvinceName,
                CommunityName = b.Address.CommunityName,
                StreetAndNumber = b.Address.StreetAndNumber
            },
            // Uncomment and implement MapToFileMetadataResponse if needed
            // RegistrationCertificatesFiles = MapToFileMetadataResponse(
            //     b.LegalPersonFiles.Where(x => x.FileType == LegalPersonFileType.RegistrationCertificate).Select(x => x.FileMetadata),
            //     copyPath
            // ),
            // RegistryExtractsFiles = MapToFileMetadataResponse(
            //     b.LegalPersonFiles.Where(x => x.FileType == LegalPersonFileType.RegistryExtract).Select(x => x.FileMetadata),
            //     copyPath
            // ),
            OwnerFullName = TranslationHelper.GetLocalizedValue(b.PersonTranslations, langCode, t => t.FirstName) + " " +
                            TranslationHelper.GetLocalizedValue(b.PersonTranslations, langCode, t => t.LastName),
            CoOwners = b.CoOwners.Select(co => new CoOwnerResponse
            {
                Id = co.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName),
                SocialCard = co.SocialCard,
                OwnershipPercentage = co.OwnershipPercentage
            }).ToList()
        }).ToList();

        return result;
    }
}
