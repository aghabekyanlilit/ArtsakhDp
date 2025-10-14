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
using ArtsakhApp.Application.BuildingFiles;
using ArtsakhApp.Application.BuildingFiles.Models.Commands;
using ArtsakhApp.Application.Buildings.Models.Commands;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public class BuildingService(
    IApplicationDbContext context,
    IAddressService addressService,
    IBuildingFileService buildingFileService,
    IAssetCoOwnershipService assetCoOwnershipService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService,
    IVerificationStatusHistoryService verificationStatusHistoryService,
    ICodeGenerator codeGenerator) : IBuildingService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Guid> CreateBuildingAsync(CreateBuildingCommand request, CancellationToken cancellationToken)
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

            var addressId = await addressService.UpsertAddressAsync(request.RegistrationAddress, cancellationToken);

            var building = new Building
            {
                PersonId = request.LegalPersonId == null ? CurrentPersonId : null,
                LegalPersonId = request.LegalPersonId,
                BuildingType = request.BuildingType,
                Area = request.Area,
                CertificateNumber = request.CertificateNumber,
                HasCertificateFiles = request.HasCertificateFiles,
                RegistrationAddressId = addressId,
                VerificationStatus = VerificationStatus.Pending,
                Code = await codeGenerator.GenerateNextCodeAsync<Building>()
            };

            await context.Buildings.AddAsync(building, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwnerIds?.Count > 0)
            {
                await HandleCoOwnershipsAsync(building, request.CoOwnerIds, cancellationToken);
            }

            //if (hasFiles)
            //{
            //    await HandleFilesAsync(building, uploadedFileIds, cancellationToken);
            //}

            await context.CommitTransactionAsync();
            return building.Id;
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

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    public async Task UpdateBuildingAsync(UpdateBuildingCommand request, CancellationToken cancellationToken)
    {
       // var uploadedFileIds = new List<Guid>();
        //bool hasNewFiles = request.FileMetadataRequests?.Count > 0;
        //bool hasDeleted = request.DeletedFileMetadataIds?.Count > 0;

        try
        {
            //if (hasNewFiles)
            //{
            //    uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(request.FileMetadataRequests!, cancellationToken);
            //}

            await context.BeginTransactionAsync();

            var building = await context.Buildings
                .Include(b => b.LegalPerson)
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(Building), request.Id);

            var currentPersonId = currentUserService.PersonId;
            bool hasEditPermission = false;

            if (currentUserService.IsInRole(Roles.SuperAdmin))
            {
                hasEditPermission = true;
            }

            else if (currentPersonId != null)
            {
                if (building.PersonId == currentPersonId)
                {
                    hasEditPermission = building.VerificationStatus is VerificationStatus.None or VerificationStatus.Pending;
                }

                else if (building.LegalPersonId.HasValue &&
                         building.LegalPerson != null &&
                         building.LegalPerson.PersonId == currentPersonId)
                {
                    hasEditPermission = building.VerificationStatus is VerificationStatus.None or VerificationStatus.Pending;
                }
            }

            if (!hasEditPermission)
            {
                await permissionCheckerService.EnsureHasPermissionAsync(
                    InformationType.Building,
                    ActionType.Edit,
                    cancellationToken);
            }

            await UpdateBuildingDetailsAsync(request, building, cancellationToken);

            if (request.RegistrationAddress != null)
            {
                await addressService.UpsertAddressAsync(request.RegistrationAddress, cancellationToken);
            }

            if (request.CoOwnerIds != null)
            {
                await UpdateCoOwnersAsync(building.Id, request.CoOwnerIds, cancellationToken);
            }

            //if (hasDeleted || hasNewFiles)
            //{
            //    await UpdateFilesAsync(building, uploadedFileIds, request.DeletedFileMetadataIds ?? [], cancellationToken);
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

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(Building building, List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
        var existingCount = await context.AssetCoOwnerships
         .CountAsync(x => x.AssetId == building.Id && x.AssetType == AssetType.Building, cancellationToken);

        var total = existingCount + coOwnerIds.Count;
        if (total > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a building.");

        var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipCommand
        {
            AssetId = building.Id,
            AssetType = AssetType.Building,
            CoOwnerIds = coOwnerIds
        };

        await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
    }

    private async Task HandleFilesAsync(Building building, List<Guid> fileMetadataIds, CancellationToken cancellationToken)
    {
        var createBuildingFileRequest = new CreateBuildingFilesCommand
        {
            BuildingId = building.Id,
            FileMetadataIds = fileMetadataIds
        };

        await buildingFileService.CreateBuildingFilesAsync(createBuildingFileRequest, cancellationToken);
    }

    private async Task UpdateBuildingDetailsAsync(UpdateBuildingCommand request, Building building, CancellationToken cancellationToken)
    {
        building.BuildingType = request.BuildingType;
        building.Area = request.Area;
        building.CertificateNumber = request.CertificateNumber;
        building.HasCertificateFiles = request.HasCertificateFiles;

        context.Buildings.Update(building);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task UpdateCoOwnersAsync(Guid buildingId, List<Guid> newCoOwnerIds, CancellationToken cancellationToken)
    {
        var existingCoOwnerIds = await context.AssetCoOwnerships
            .Where(x => x.AssetId == buildingId)
            .Select(x => x.PersonId)
            .ToListAsync(cancellationToken);

        var toAdd = newCoOwnerIds.Except(existingCoOwnerIds).ToList();
        var toRemove = existingCoOwnerIds.Except(newCoOwnerIds).ToList();

        var totalAfterChange = existingCoOwnerIds.Count - toRemove.Count + toAdd.Count;
        if (totalAfterChange > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a building.");

        if (toRemove.Count > 0)
        {
            var deleteRequest = new DeleteAssetCoOwnershipCommand
            {
                AssetId = buildingId,
                AssetType = AssetType.Building,
                CoOwnerIds = toRemove
            };
            await assetCoOwnershipService.DeleteAssetCoOwnershipsAsync(deleteRequest, cancellationToken);
        }

        if (toAdd.Count > 0)
        {
            var createRequest = new CreateAssetCoOwnershipCommand
            {
                AssetId = buildingId,
                AssetType = AssetType.Building,
                CoOwnerIds = toAdd
            };
            await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createRequest, cancellationToken);
        }
    }

    private async Task UpdateFilesAsync(
        Building building,
        List<Guid> newFileMetadataIds,
        List<Guid> deletedFileMetadataIds,
        CancellationToken cancellationToken)
    {
        if (deletedFileMetadataIds?.Count > 0)
        {
            var deleteRequest = new DeleteBuildingFilesCommand  
            {
                BuildingId = building.Id,
                FileMetadataIds = deletedFileMetadataIds
            };
            await buildingFileService.DeleteBuildingFilesAsync(deleteRequest, cancellationToken);
        }

        if (newFileMetadataIds?.Count > 0)
        {
            var addRequest = new CreateBuildingFilesCommand
            {
                BuildingId = building.Id,
                FileMetadataIds = newFileMetadataIds
            };
            await buildingFileService.CreateBuildingFilesAsync(addRequest, cancellationToken);
        }
    }

    public async Task<BuildingResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(language);

        var buildingData = await context.Buildings
           .AsNoTracking()
           .Where(b => b.Id == id)
           .Select(b => new
           {
               b.Id,
               b.BuildingType,
               b.Area,
               b.CertificateNumber,
               b.HasCertificateFiles,
               b.VerificationStatus,
               PersonOwnerTranslations = b.Person != null ? b.Person.PersonTranslations : b.LegalPerson.Person.PersonTranslations,
               PersonOwnerSocialCard = b.Person != null ? b.Person.SocialCard : b.LegalPerson.Person.SocialCard,

               LegalPersonOwnerName = b.LegalPerson != null ? b.LegalPerson.Name : null,
               LegalPersonOwnerCode = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
               Address = new
               {
                   b.RegistrationAddress.Id,
                   b.RegistrationAddress.RepublicId,
                   b.RegistrationAddress.ProvinceId,
                   b.RegistrationAddress.CommunityId,
                   b.RegistrationAddress.StreetAndNumber,
                   RepublicName = b.RegistrationAddress.Republic.RepublicContents
                       .Where(r => r.Language == language)
                       .Select(r => r.Name)
                       .FirstOrDefault(),
                   ProvinceName = b.RegistrationAddress.Province.ProvinceContents
                       .Where(p => p.Language == language)
                       .Select(p => p.Name)
                       .FirstOrDefault(),
                   CommunityName = b.RegistrationAddress.Community.CommunityContents
                       .Where(c => c.Language == language)
                       .Select(c => c.Name)
                       .FirstOrDefault()
               }
           })
           .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException(nameof(Building));

        var coOwnersData = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.AssetId == id && a.AssetType == AssetType.Building)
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

        if (buildingData.PersonOwnerTranslations != null)
        {
            ownerFullName = TranslationHelper.GetLocalizedValue(buildingData.PersonOwnerTranslations, langCode, t => t.FirstName)
                             + " " +
                             TranslationHelper.GetLocalizedValue(buildingData.PersonOwnerTranslations, langCode, t => t.LastName);
            ownerSocialCard = buildingData.PersonOwnerSocialCard;
        }

        if (buildingData.LegalPersonOwnerName != null)
        {
            ownerFullName += buildingData.LegalPersonOwnerCode != null
                    ? $" ({buildingData.LegalPersonOwnerName} - {buildingData.LegalPersonOwnerCode})"
                    : $" ({buildingData.LegalPersonOwnerName})";
        }

        var buildingResponse = new BuildingResponse
        {
            Id = buildingData.Id,
            BuildingType = buildingData.BuildingType,
            Area = buildingData.Area,
            CertificateNumber = buildingData.CertificateNumber,
            HasCertificateFiles = buildingData.HasCertificateFiles,
            VerificationStatus = buildingData.VerificationStatus,
            OwnerFullName = ownerFullName,
            OwnerSocialCard = ownerSocialCard,
            Address = new AddressResponse
            {
                Id = buildingData.Address.Id,
                RepublicId = buildingData.Address.RepublicId,
                ProvinceId = buildingData.Address.ProvinceId,
                CommunityId = buildingData.Address.CommunityId,
                StreetAndNumber = buildingData.Address.StreetAndNumber,
                RepublicName = buildingData.Address.RepublicName,
                ProvinceName = buildingData.Address.ProvinceName,
                CommunityName = buildingData.Address.CommunityName
            },
            CoOwners = coOwners
        };

        return buildingResponse;
    }

    public async Task<PaginatedList<BuildingInfoResponse>> GetAllPaginatedAsync(
        GetPaginatedBuildingsQuery query, 
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var buidingsQueryable = context.Buildings
            .AsNoTracking()
            .Include(b => b.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(b => b.LegalPerson)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            buidingsQueryable = buidingsQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.CertificateNumber))
            buidingsQueryable = buidingsQueryable.Where(u => u.CertificateNumber!.Contains(query.CertificateNumber));

        if (query.MinArea.HasValue)
            buidingsQueryable = buidingsQueryable.Where(x => x.Area >= query.MinArea.Value);

        if (query.MaxArea.HasValue)
            buidingsQueryable = buidingsQueryable.Where(x => x.Area <= query.MaxArea.Value);

        if (query.BuildingType.HasValue)
            buidingsQueryable = buidingsQueryable.Where(u => u.BuildingType == query.BuildingType.Value);

        if (query.RepublicId.HasValue)
            buidingsQueryable = buidingsQueryable.Where(u => u.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            buidingsQueryable = buidingsQueryable.Where(u => u.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            buidingsQueryable = buidingsQueryable.Where(u => u.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            buidingsQueryable = buidingsQueryable.Where(u => u.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            buidingsQueryable = buidingsQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        var assetType = AssetType.Building;

        var queryable = buidingsQueryable
            .OrderByDescending(b => b.Created)
            .Select(x => new
            {
                Building = x,
                Address = new AddressResponse
                {
                    Id = x.RegistrationAddress.Id,
                    RepublicName = x.RegistrationAddress.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = x.RegistrationAddress.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = x.RegistrationAddress.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    StreetAndNumber = x.RegistrationAddress.StreetAndNumber
                },
                FirstCoOwnerSocialCard = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .FirstOrDefault(),

                AdditionalCoOwnerCount = Math.Max(
                    context.AssetCoOwnerships.Count(a => a.AssetId == x.Id && a.AssetType == assetType) - 1, 0),
            })
            .AsNoTracking();

        var list = await queryable
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new BuildingInfoResponse
        {
            Id = x.Building.Id,
            Code = x.Building.Code,
            BuildingType = x.Building.BuildingType,
            Area = x.Building.Area,
            CertificateNumber = x.Building.CertificateNumber,
            HasCertificateFiles = x.Building.HasCertificateFiles,
            VerificationStatus = x.Building.VerificationStatus,
            Address = x.Address,
            OwnerFullName = x.Building.LegalPerson != null ? x.Building.LegalPerson.Name 
                            : TranslationHelper.GetLocalizedValue(x.Building.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(x.Building.Person.PersonTranslations, langCode, t => t.LastName),
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount
        }).ToList();

        return new PaginatedList<BuildingInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task<List<BuildingResponse>> GetUserBuildingsAsync(
        GetUserBuildingsQuery query, 
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var buildingsQuery = context.Buildings.AsNoTracking();

        if (query.LegalPersonId.HasValue)
        {
            buildingsQuery = buildingsQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            var personId = query.PersonId ?? CurrentPersonId;

            buildingsQuery = buildingsQuery.Where(b =>
                b.PersonId == personId);
        }

        var buildings = await buildingsQuery
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.RegistrationAddressId,
                b.VerificationStatus,
                b.Code
            })
            .ToListAsync(cancellationToken);

        var addressIds = buildings.Select(b => b.RegistrationAddressId).Distinct().ToList();
        var buildingIds = buildings.Select(b => b.Id).ToList();

        var addresses = await context.Addresses
            .AsNoTracking()
            .Where(a => addressIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                a.StreetAndNumber,
                RepublicName = a.Republic.RepublicContents
                    .Where(rc => rc.Language == language)
                    .Select(rc => rc.Name)
                    .FirstOrDefault(),
                ProvinceName = a.Province.ProvinceContents
                    .Where(pc => pc.Language == language)
                    .Select(pc => pc.Name)
                    .FirstOrDefault(),
                CommunityName = a.Community.CommunityContents
                    .Where(cc => cc.Language == language)
                    .Select(cc => cc.Name)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => buildingIds.Contains(a.AssetId) && a.AssetType == AssetType.Building)
            .Select(a => new
            {
                a.Id,
                a.PersonId,
                a.AssetId,
                a.OwnershipPercentage,
                a.Person.SocialCard,
                a.Person.PersonTranslations,
                a.Person.Birthdate
            })
            .ToListAsync(cancellationToken);

        var coOwnersGrouped = coOwnersRaw
            .GroupBy(c => c.AssetId)
            .ToDictionary(g => g.Key, g => g.Select(a => new CoOwnerResponse
            {
                Id = a.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.FirstName) + " " +
                       TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.LastName) + " " +
                       TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.MiddleName),
                SocialCard = a.SocialCard,
                OwnershipPercentage = a.OwnershipPercentage,
                Birthdate = a.Birthdate
            }).ToList());

        var result = buildings.Select(b =>
        {
            var address = addresses.FirstOrDefault(a => a.Id == b.RegistrationAddressId);

            return new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                VerificationStatus = b.VerificationStatus,
                Code = b.Code,
                Address = address == null ? null : new AddressResponse
                {
                    Id = address.Id,
                    StreetAndNumber = address.StreetAndNumber,
                    RepublicName = address.RepublicName,
                    ProvinceName = address.ProvinceName,
                    CommunityName = address.CommunityName
                },
                CoOwners = coOwnersGrouped.TryGetValue(b.Id, out List<CoOwnerResponse>? value) ? value : []
            };
        }).ToList();

        return result;
    }

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        var building = await context.Buildings
            .FirstOrDefaultAsync(x => x.Id == request.EntityId, cancellationToken)
            ?? throw new NotFoundException(nameof(Building), request.EntityId);
    
        var oldStatus = building.VerificationStatus;
    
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
                            InformationType.Building,
                            new[] { oldStatus.ToRequiredActionType(), ActionType.Reject },
                            cancellationToken);
                }
                else
                {
                    var requiredActionType = oldStatus.GetRequiredActionType(newStatus);

                    await permissionCheckerService.EnsureHasPermissionAsync(
                        InformationType.Building,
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
           building.Id,
           VerificationEntityType.Building,
           oldStatus,
           newStatus,
           request.Comment,
           cancellationToken);

        building.VerificationStatus = newStatus;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<CoOwnedBuildingResponse>> GetCoOwnedBuildingsAsync(
        GetCoOwnedBuildingsQuery query, CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var personId = query.PersonId ?? CurrentPersonId;

        var coOwnedBuildingIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.Building)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (!coOwnedBuildingIds.Any())
            return new List<CoOwnedBuildingResponse>();

        var buildings = await context.Buildings
            .AsNoTracking()
            .Where(b => coOwnedBuildingIds.Contains(b.Id))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.RegistrationAddressId,
                OwnerId = b.PersonId ?? b.LegalPersonId,
                OwnerTranslations = b.Person != null ? b.Person.PersonTranslations : null,
                OwnerSocialCard = b.Person != null ? b.Person.SocialCard : null,
                LegalPersonName = b.LegalPerson != null ? b.LegalPerson.Name : null,
                LegalPersonTaxNumber = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
            })
            .ToListAsync(cancellationToken);

        var addressIds = buildings.Select(b => b.RegistrationAddressId).Distinct().ToList();

        var addresses = await context.Addresses
            .AsNoTracking()
            .Where(a => addressIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                a.StreetAndNumber,
                RepublicName = a.Republic.RepublicContents
                    .Where(rc => rc.Language == language)
                    .Select(rc => rc.Name)
                    .FirstOrDefault(),
                ProvinceName = a.Province.ProvinceContents
                    .Where(pc => pc.Language == language)
                    .Select(pc => pc.Name)
                    .FirstOrDefault(),
                CommunityName = a.Community.CommunityContents
                    .Where(cc => cc.Language == language)
                    .Select(cc => cc.Name)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedBuildingIds.Contains(a.AssetId) && a.AssetType == AssetType.Building)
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

        return buildings.Select(b =>
        {
            var address = addresses.FirstOrDefault(a => a.Id == b.RegistrationAddressId);

            return new CoOwnedBuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                Address = address == null ? null : new AddressResponse
                {
                    Id = address.Id,
                    StreetAndNumber = address.StreetAndNumber,
                    RepublicName = address.RepublicName,
                    ProvinceName = address.ProvinceName,
                    CommunityName = address.CommunityName
                },
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId ?? Guid.Empty,
                    FullName = b.OwnerTranslations != null
                        ? TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                          TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName)
                        : b.LegalPersonName ?? string.Empty,
                    SocialCard = b.OwnerSocialCard ?? b.LegalPersonTaxNumber ?? string.Empty
                },
                CoOwners = coOwnersGrouped.TryGetValue(b.Id, out var value) ? value : []
            };
        }).ToList();
    }

    public async Task<List<BuildingResponse>> GetFamilyBuildingsAsync(
        GetFamilyBuildingsQuery query, 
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

        var buildings = await context.Buildings
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.VerificationStatus,
                b.Person.PersonTranslations,
                b.Code,
                RegistrationAddress = new
                {
                    b.RegistrationAddress.Id,
                    b.RegistrationAddress.Republic.RepublicContents,
                    b.RegistrationAddress.Province.ProvinceContents,
                    b.RegistrationAddress.Community.CommunityContents,
                    b.RegistrationAddress.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.Building)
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

        var result = buildings.Select(b =>
        {
            return new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                VerificationStatus = b.VerificationStatus,
                Code = b.Code,
                Address = new AddressResponse
                {
                    Id = b.RegistrationAddress.Id,
                    RepublicName = b.RegistrationAddress.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                    ProvinceName = b.RegistrationAddress.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                    CommunityName = b.RegistrationAddress.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                    StreetAndNumber = b.RegistrationAddress.StreetAndNumber
                },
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
            };
        }).ToList();

        return result;
    }
}
