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
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public class LandService(
    IApplicationDbContext context,
    IAddressService addressService,
    IAssetCoOwnershipService assetCoOwnershipService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService,
    IVerificationStatusHistoryService verificationStatusHistoryService,
    ICodeGenerator codeGenerator) : ILandService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Guid> CreateAsync(CreateLandCommand request, CancellationToken cancellationToken)
    {
        //var uploadedFileIds = new List<Guid>();
        //bool hasFiles = request.FileMetadataRequests?.Count > 0;

        try
        {
            //if (hasFiles)
            //{
            //    uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(request.FileMetadataRequests!, cancellationToken);
            //}

            await context.BeginTransactionAsync();

            if (request.LegalPersonId.HasValue)
            {
                var legalPerson = await context.LegalPeople
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == request.LegalPersonId, cancellationToken)
                    ?? throw new NotFoundException(nameof(LegalPerson));

                if (legalPerson.VerificationStatus != VerificationStatus.Approved)
                    throw new RestApiResponseException("LegalPerson is not approved.");

                if (legalPerson.PersonId != CurrentPersonId)
                    throw new RestApiResponseException("You do not have permission to add assets for this LegalPerson.");
            }
            else
            {
                var personExists = await context.People
                     .AsNoTracking()
                     .AnyAsync(x => x.Id == CurrentPersonId && x.VerificationStatus == VerificationStatus.Approved, cancellationToken);

                if (!personExists)
                    throw new RestApiResponseException("Person is not approved.");
            }

            var addressId = await addressService.UpsertAddressAsync(request.Address, cancellationToken);

            var land = new Land
            {
                PersonId = request.LegalPersonId == null ? CurrentPersonId : null,
                LegalPersonId = request.LegalPersonId,
                LandType = request.LandType,
                Area = request.Area,
                CertificateNumber = request.CertificateNumber,
                HasCertificateFiles = request.HasCertificateFiles,
                AddressId = addressId,
                VerificationStatus = VerificationStatus.Pending,
                Code = await codeGenerator.GenerateNextCodeAsync<Land>()
            };

            await context.Lands.AddAsync(land, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwnerIds?.Count > 0)
            {
                await HandleCoOwnershipsAsync(land, request.CoOwnerIds, cancellationToken);
            }

            //if (hasFiles)
            //{
            //    await HandleFilesAsync(land, uploadedFileIds, cancellationToken);
            //}

            await context.CommitTransactionAsync();
            return land.Id;
        }
        catch (Exception ex)
        {
            //if (uploadedFileIds.Count > 0)
            //{
            //    foreach (var fileId in uploadedFileIds)
            //    {
            //        await fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken);
            //    }
            //}

            throw new RestApiResponseException($"Error while creating land: {ex.Message}");
        }
    }

    public async Task UpdateAsync(UpdateLandCommand request, CancellationToken cancellationToken)
    {
        //var uploadedFileIds = new List<Guid>();
        // bool hasNewFiles = request.FileMetadataRequests?.Count > 0;
        // bool hasDeleted = request.DeletedFileMetadataIds?.Count > 0;

        try
        {
            //if (hasNewFiles)
            //{
            //    uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(request.FileMetadataRequests!, cancellationToken);
            //}

            await context.BeginTransactionAsync();

            var land = await context.Lands
                .Include(l => l.LegalPerson)
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(Land));

            var currentPersonId = currentUserService.PersonId;
            bool hasEditPermission = false;

            if (currentUserService.IsInRole(Roles.SuperAdmin))
            {
                hasEditPermission = true;
            }

            else if (currentPersonId != null)
            {
                if (land.PersonId == currentPersonId)
                {
                    hasEditPermission = land.VerificationStatus is VerificationStatus.None or VerificationStatus.Pending;
                }

                else if (land.LegalPersonId.HasValue &&
                         land.LegalPerson != null &&
                         land.LegalPerson.PersonId == currentPersonId)
                {
                    hasEditPermission = land.VerificationStatus is VerificationStatus.None or VerificationStatus.Pending;
                }
            }

            if (!hasEditPermission)
            {
                await permissionCheckerService.EnsureHasPermissionAsync(
                    InformationType.Land,
                    ActionType.Edit,
                    cancellationToken);
            }

            await UpdateLandDetailsAsync(request, land, cancellationToken);

            if (request.Address != null)
            {
                await addressService.UpsertAddressAsync(request.Address, cancellationToken);
            }

            if (request.CoOwnerIds != null)
            {
                await UpdateCoOwnersAsync(land.Id, request.CoOwnerIds, cancellationToken);
            }

            //if (hasDeleted || hasNewFiles)
            //{
            //    await UpdateFilesAsync(land, uploadedFileIds, request.DeletedFileMetadataIds ?? [], cancellationToken);
            //}

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            //if (uploadedFileIds.Count > 0)
            //{
            //    foreach (var fileId in uploadedFileIds)
            //    {
            //        await fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken);
            //    }
            //}

            throw new RestApiResponseException($"Error while creating land: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(Land land, List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
        var existingCount = await context.AssetCoOwnerships
         .CountAsync(x => x.AssetId == land.Id && x.AssetType == AssetType.Land, cancellationToken);

        var total = existingCount + coOwnerIds.Count;
        if (total > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a land.");

        var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipCommand
        {
            AssetId = land.Id,
            AssetType = AssetType.Land,
            CoOwnerIds = coOwnerIds
        };

        await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
    }

    //private async Task HandleFilesAsync(Land land, List<Guid> fileMetadataIds, CancellationToken cancellationToken)
    //{
    //    var createBuildingFileRequest = new CreateLandFilesCommand
    //    {
    //        LandId = land.Id,
    //        FileMetadataIds = fileMetadataIds
    //    };

    //    await landFileService.CreateLandFilesAsync(createBuildingFileRequest, cancellationToken);
    //}

    private async Task UpdateLandDetailsAsync(UpdateLandCommand request, Land land, CancellationToken cancellationToken)
    {
        land.LandType = request.LandType;
        land.Area = request.Area;
        land.CertificateNumber = request.CertificateNumber;
        land.HasCertificateFiles = request.HasCertificateFiles;

        context.Lands.Update(land);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task UpdateCoOwnersAsync(Guid landId, List<Guid> newCoOwnerIds, CancellationToken cancellationToken)
    {
        var existingCoOwnerIds = await context.AssetCoOwnerships
                   .Where(x => x.AssetId == landId)
                   .Select(x => x.PersonId)
                   .ToListAsync(cancellationToken);

        var toAdd = newCoOwnerIds.Except(existingCoOwnerIds).ToList();
        var toRemove = existingCoOwnerIds.Except(newCoOwnerIds).ToList();

        var totalAfterChange = existingCoOwnerIds.Count - toRemove.Count + toAdd.Count;
        if (totalAfterChange > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a land.");

        if (toRemove.Count != 0)
        {
            var deleteRequest = new DeleteAssetCoOwnershipCommand
            {
                AssetId = landId,
                AssetType = AssetType.Land,
                CoOwnerIds = toRemove
            };
            await assetCoOwnershipService.DeleteAssetCoOwnershipsAsync(deleteRequest, cancellationToken);
        }

        if (toAdd.Count != 0)
        {
            var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipCommand
            {
                AssetId = landId,
                AssetType = AssetType.Land,
                CoOwnerIds = toAdd
            };
            await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
        }
    }

    //private async Task UpdateFilesAsync(
    //    Land land,
    //    List<Guid> newFileMetadataIds,
    //    List<Guid> deletedFileMetadataIds,
    //    CancellationToken cancellationToken)
    //{
    //    if (deletedFileMetadataIds?.Count > 0)
    //    {
    //        var deleteRequest = new DeleteLandFilesCommand
    //        {
    //            LandId = land.Id,
    //            FileMetadataIds = deletedFileMetadataIds
    //        };
    //        await landFileService.DeleteLandFilesAsync(deleteRequest, cancellationToken);
    //    }

    //    if (newFileMetadataIds?.Count > 0)
    //    {
    //        var addRequest = new CreateLandFilesCommand
    //        {
    //            LandId = land.Id,
    //            FileMetadataIds = newFileMetadataIds
    //        };
    //        await landFileService.CreateLandFilesAsync(addRequest, cancellationToken);
    //    }
    //}

    public async Task<LandResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var langCode = LanguageHelper.ToCode(language);

        var landData = await context.Lands
           .AsNoTracking()
           .Where(l => l.Id == id)
           .Select(l => new
           {
               l.Id,
               l.LandType,
               l.Area,
               l.CertificateNumber,
               l.HasCertificateFiles,
               l.VerificationStatus,
               PersonOwnerTranslations = l.Person != null ? l.Person.PersonTranslations : l.LegalPerson.Person.PersonTranslations,
               PersonOwnerSocialCard = l.Person != null ? l.Person.SocialCard : l.LegalPerson.Person.SocialCard,

               LegalPersonOwnerName = l.LegalPerson != null ? l.LegalPerson.Name : null,
               LegalPersonOwnerCode = l.LegalPerson != null ? l.LegalPerson.TaxNumber : null,
               Address = new
               {
                   l.Address.Id,
                   l.Address.RepublicId,
                   l.Address.ProvinceId,
                   l.Address.CommunityId,
                   l.Address.StreetAndNumber,
                   RepublicName = l.Address.Republic.RepublicContents
                       .Where(r => r.Language == language)
                       .Select(r => r.Name)
                       .FirstOrDefault(),
                   ProvinceName = l.Address.Province.ProvinceContents
                       .Where(p => p.Language == language)
                       .Select(p => p.Name)
                       .FirstOrDefault(),
                   CommunityName = l.Address.Community.CommunityContents
                       .Where(c => c.Language == language)
                       .Select(c => c.Name)
                       .FirstOrDefault()
               }
           })
           .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException(nameof(Land));

        var coOwnersData = await context.AssetCoOwnerships
           .AsNoTracking()
           .Where(a => a.AssetId == id && a.AssetType == AssetType.Land)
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

        string? ownerFullName = null;
        string? ownerSocialCard = null;

        if (landData.PersonOwnerTranslations != null)
        {
            ownerFullName = TranslationHelper.GetLocalizedValue(landData.PersonOwnerTranslations, langCode, t => t.FirstName)
                             + " " +
                             TranslationHelper.GetLocalizedValue(landData.PersonOwnerTranslations, langCode, t => t.LastName);
            ownerSocialCard = landData.PersonOwnerSocialCard;
        }
        if (landData.LegalPersonOwnerName != null)
        {
            ownerFullName += landData.LegalPersonOwnerCode != null
                    ? $" ({landData.LegalPersonOwnerName} - {landData.LegalPersonOwnerCode})"
                    : $" ({landData.LegalPersonOwnerName})";
        }

        var landResponse = new LandResponse
        {
            Id = landData.Id,
            LandType = landData.LandType,
            Area = landData.Area,
            CertificateNumber = landData.CertificateNumber,
            HasCertificateFiles = landData.HasCertificateFiles,
            VerificationStatus = landData.VerificationStatus,
            Address = new AddressResponse
            {
                Id = landData.Address.Id,
                RepublicId = landData.Address.RepublicId,
                ProvinceId = landData.Address.ProvinceId,
                CommunityId = landData.Address.CommunityId,
                StreetAndNumber = landData.Address.StreetAndNumber,
                RepublicName = landData.Address.RepublicName,
                ProvinceName = landData.Address.ProvinceName,
                CommunityName = landData.Address.CommunityName
            },
            OwnerFullName = ownerFullName,
            OwnerSocialCard = ownerSocialCard,
            CoOwners = coOwners
            // Optional: uncomment when needed
            //Files = l.LandFiles.Select(f => new FileMetadataResponse
            //{
            //    Id = f.FileMetadata.Id,
            //    Filename = f.FileMetadata.Filename,
            //    Path = f.FileMetadata.Path,
            //    FileSize = f.FileMetadata.FileSize,
            //    Extenstion = f.FileMetadata.Extenstion,
            //    CopyPath = $"{copyPath}/{f.FileMetadata.Path}"
            //}).ToList()
        };

        return landResponse;
    }

    public async Task<PaginatedList<LandInfoResponse>> GetAllPaginatedAsync(GetPaginatedLandsQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var landsQueryable = context.Lands
           .AsNoTracking()
           .Include(l => l.Person)
                .ThenInclude(p => p.PersonTranslations)
           .Include(b => b.LegalPerson)
           .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            landsQueryable = landsQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.CertificateNumber))
            landsQueryable = landsQueryable.Where(u => u.CertificateNumber!.Contains(query.CertificateNumber));

        if (query.MinArea.HasValue)
            landsQueryable = landsQueryable.Where(x => x.Area >= query.MinArea.Value);

        if (query.MaxArea.HasValue)
            landsQueryable = landsQueryable.Where(x => x.Area <= query.MaxArea.Value);

        if (query.LandType.HasValue)
            landsQueryable = landsQueryable.Where(u => u.LandType == query.LandType.Value);

        if (query.RepublicId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            landsQueryable = landsQueryable.Where(u => u.Address.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            landsQueryable = landsQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        var assetType = AssetType.Land;

        var queryable = landsQueryable
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                Land = l,
                Address = new AddressResponse
                {
                    Id = l.Address.Id,
                    RepublicName = l.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = l.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = l.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    StreetAndNumber = l.Address.StreetAndNumber
                },
                FirstCoOwnerSocialCard = context.AssetCoOwnerships
                    .Where(a => a.AssetId == l.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .FirstOrDefault(),
                AdditionalCoOwnerCount = Math.Max(
                    context.AssetCoOwnerships.Count(a => a.AssetId == l.Id && a.AssetType == assetType) - 1, 0)
            })
            .AsNoTracking();

        var list = await queryable
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new LandInfoResponse
        {
            Id = x.Land.Id,
            Code = x.Land.Code,
            LandType = x.Land.LandType,
            Area = x.Land.Area,
            CertificateNumber = x.Land.CertificateNumber,
            HasCertificateFiles = x.Land.HasCertificateFiles,
            VerificationStatus = x.Land.VerificationStatus,
            Address = x.Address,
            OwnerFullName = x.Land.LegalPerson != null ? x.Land.LegalPerson.Name
                            : TranslationHelper.GetLocalizedValue(x.Land.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(x.Land.Person.PersonTranslations, langCode, t => t.LastName),
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount
        }).ToList();

        return new PaginatedList<LandInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task<List<LandResponse>> GetUserLandsAsync(
        GetUserLandsQuery query, 
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var landsQuery = context.Lands.AsNoTracking();

        if (query.LegalPersonId.HasValue)
        {
            landsQuery = landsQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            var personId = query.PersonId ?? CurrentPersonId;

            landsQuery = landsQuery.Where(b =>
                b.PersonId == personId);
        }

        var lands = await landsQuery
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                l.Code,
                Address = new
                {
                    l.Address.Id,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents,
                    l.Address.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == l.Id && a.AssetType == AssetType.Land)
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

        var result = lands.Select(l => new LandResponse
        {
            Id = l.Id,
            LandType = l.LandType,
            Area = l.Area,
            CertificateNumber = l.CertificateNumber,
            HasCertificateFiles = l.HasCertificateFiles,
            VerificationStatus = l.VerificationStatus,
            Code = l.Code,
            Address = new AddressResponse
            {
                Id = l.Address.Id,
                RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                StreetAndNumber = l.Address.StreetAndNumber
            },
            CoOwners = l.CoOwners.Select(co => new CoOwnerResponse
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

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        var land = await context.Lands
           .FirstOrDefaultAsync(x => x.Id == request.EntityId, cancellationToken)
           ?? throw new NotFoundException(nameof(Land), request.EntityId);

        var oldStatus = land.VerificationStatus;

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
                            InformationType.Land,
                            new[] { oldStatus.ToRequiredActionType(), ActionType.Reject },
                            cancellationToken);
                }
                else
                {
                    var requiredActionType = oldStatus.GetRequiredActionType(newStatus);

                    await permissionCheckerService.EnsureHasPermissionAsync(
                        InformationType.Land,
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
            land.Id,
            VerificationEntityType.Land,
            oldStatus,
            newStatus,
            request.Comment,
            cancellationToken);

        land.VerificationStatus = newStatus;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<CoOwnedLandResponse>> GetCoOwnedLandsAsync(
        GetCoOwnedLandsQuery query, 
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId ?? CurrentPersonId;

        var coOwnedLandIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.Land)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (!coOwnedLandIds.Any())
            return new List<CoOwnedLandResponse>();

        var lands = await context.Lands
            .AsNoTracking()
            .Where(l => coOwnedLandIds.Contains(l.Id))
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                OwnerId = l.PersonId,
                OwnerTranslations = l.Person != null ? l.Person.PersonTranslations : null,
                OwnerSocialCard = l.Person != null ? l.Person.SocialCard : null,
                LegalPersonName = l.LegalPerson != null ? l.LegalPerson.Name : null,
                LegalPersonTaxNumber = l.LegalPerson != null ? l.LegalPerson.TaxNumber : null,
                Address = new
                {
                    l.Address.Id,
                    l.Address.StreetAndNumber,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents
                }
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedLandIds.Contains(a.AssetId) && a.AssetType == AssetType.Land)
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

        return lands.Select(l =>
        {
            var coOwners = coOwnersGrouped.TryGetValue(l.Id, out var value)
                ? value.Where(co => co.Id != l.OwnerId).ToList()
                : new List<CoOwnerResponse>();

            return new CoOwnedLandResponse
            {
                Id = l.Id,
                LandType = l.LandType,
                Area = l.Area,
                CertificateNumber = l.CertificateNumber,
                HasCertificateFiles = l.HasCertificateFiles,
                VerificationStatus = l.VerificationStatus,
                Address = new AddressResponse
                {
                    Id = l.Address.Id,
                    StreetAndNumber = l.Address.StreetAndNumber,
                    RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                    ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                    CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? ""
                },
                Owner = new OwnerResponse
                {
                    Id = l.OwnerId ?? Guid.Empty,
                    FullName = l.OwnerTranslations != null
                        ? TranslationHelper.GetLocalizedValue(l.OwnerTranslations, langCode, t => t.FirstName) + " " +
                          TranslationHelper.GetLocalizedValue(l.OwnerTranslations, langCode, t => t.LastName)
                        : l.LegalPersonName ?? string.Empty,
                    SocialCard = l.OwnerSocialCard ?? l.LegalPersonTaxNumber ?? string.Empty
                },
                CoOwners = coOwners
            };
        }).ToList();
    }

    public async Task<List<LandResponse>> GetFamilyLandsAsync(GetFamilyLandsQuery query, CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var familyIds = await context.PersonRelationships
               .AsNoTracking()
               .Where(r => r.FromPersonId == query.HeadPersonId)
               .Select(r => r.ToPersonId)
               .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var lands = await context.Lands
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                l.Person.PersonTranslations,
                l.Code,
                Address = new
                {
                    l.Address.Id,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents,
                    l.Address.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == l.Id && a.AssetType == AssetType.Land)
                    .Select(a => new
                    {
                        a.Id,
                        a.PersonId,
                        a.OwnershipPercentage,
                        a.Person.SocialCard,
                        a.Person.PersonTranslations
                    }).ToList()
            })
            .ToListAsync(cancellationToken);

        var result = lands.Select(l => new LandResponse
        {
            Id = l.Id,
            LandType = l.LandType,
            Area = l.Area,
            CertificateNumber = l.CertificateNumber,
            HasCertificateFiles = l.HasCertificateFiles,
            VerificationStatus = l.VerificationStatus,
            Code = l.Code,
            Address = new AddressResponse
            {
                Id = l.Address.Id,
                RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                StreetAndNumber = l.Address.StreetAndNumber
            },
            OwnerFullName = TranslationHelper.GetLocalizedValue(l.PersonTranslations, langCode, t => t.FirstName) + " " +
                            TranslationHelper.GetLocalizedValue(l.PersonTranslations, langCode, t => t.LastName),
            CoOwners = l.CoOwners.Select(co => new CoOwnerResponse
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
