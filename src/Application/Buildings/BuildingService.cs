using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.BuildingFiles;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Buildings.Models.Commands;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.BuildingFiles.Models.Commands;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application.PermissionChecker;

namespace ArtsakhApp.Application.Buildings;
public class BuildingService(
    IApplicationDbContext context,
    IAddressService addressService,
    IBuildingFileService buildingFileService,
    IAssetCoOwnershipService assetCoOwnershipService,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService) : IBuildingService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Guid> CreateBuildingAsync(ParsedCreateBuildingRequest request, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = request.FileMetadataRequests?.Count > 0;

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(request.FileMetadataRequests!, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var personId = await context.People
                .AsNoTracking()
                .Where(x => x.Id == CurrentPersonId)
                .Select(x => x.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var address = await addressService.UpsertAddressAsync(request.RegistrationAddress, false, cancellationToken);

            var building = new Building
            {
                PersonId = personId,
                BuildingType = request.BuildingType,
                Area = request.Area,
                CertificateNumber = request.CertificateNumber,
                CertificateDetails = request.CertificateDetails,
                RegistrationAddressId = address.Id,
                VerificationStatus = VerificationStatus.Pending,
            };

            await context.Buildings.AddAsync(building, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwnerIds?.Count > 0)
            {
                await HandleCoOwnershipsAsync(building, request.CoOwnerIds, cancellationToken);
            }

            if (hasFiles)
            {
                await HandleFilesAsync(building, uploadedFileIds, cancellationToken);
            }

            await context.CommitTransactionAsync();
            return building.Id;
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    public async Task UpdateBuildingAsync(ParsedUpdateBuildingRequest request, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasNewFiles = request.FileMetadataRequests?.Count > 0;
        bool hasDeleted = request.DeletedFileMetadataIds?.Count > 0;

        try
        {
            if (hasNewFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(request.FileMetadataRequests!, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var building = await context.Buildings
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException("Building not found");

            await UpdateBuildingDetailsAsync(request, building, cancellationToken);

            if (request.RegistrationAddress != null)
            {
                await addressService.UpsertAddressAsync(request.RegistrationAddress, false, cancellationToken);
            }

            if (request.CoOwnerIds != null)
            {
                await UpdateCoOwnersAsync(building.Id, request.CoOwnerIds, cancellationToken);
            }

            if (hasDeleted || hasNewFiles)
            {
                await UpdateFilesAsync(building, uploadedFileIds, request.DeletedFileMetadataIds ?? [], cancellationToken);
            }

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(Building building, List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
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

    private async Task UpdateBuildingDetailsAsync(ParsedUpdateBuildingRequest request, Building building, CancellationToken cancellationToken)
    {
        building.BuildingType = request.BuildingType;
        building.Area = request.Area;
        building.CertificateNumber = request.CertificateNumber;
        building.CertificateDetails = request.CertificateDetails;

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

    public async Task<BuildingResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var building = await context.Buildings
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                CertificateDetails = b.CertificateDetails,
                Address = new AddressResponse
                {
                    Id = b.RegistrationAddress.Id,
                    RepublicId = b.RegistrationAddress.RepublicId,
                    ProvinceId = b.RegistrationAddress.ProvinceId,
                    CommunityId = b.RegistrationAddress.CommunityId,
                    StreetAndNumber = b.RegistrationAddress.StreetAndNumber
                },
                Files = b.BuildingFiles.Select(x => new FileMetadataResponse
                {
                    Id = x.FileMetadata.Id,
                    Filename = x.FileMetadata.Filename,
                    Path = x.FileMetadata.Path,
                    FileSize = x.FileMetadata.FileSize,
                    Extenstion = x.FileMetadata.Extenstion,
                    CopyPath = $"{copyPath}/{x.FileMetadata.Path}"
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Building));

        return building;
    }

    public async Task<PaginatedList<BuildingResponse>> GetAllPaginatedAsync(GetPaginatedBuildingsQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;

        return await context.Buildings
            .AsNoTracking()
            .OrderByDescending(b => b.Created)
            .Select(b => new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                CertificateDetails = b.CertificateDetails,
                Address = new AddressResponse
                {
                    Id = b.RegistrationAddress.Id,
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
                        .FirstOrDefault(),
                    StreetAndNumber = b.RegistrationAddress.StreetAndNumber
                },
                Files = b.BuildingFiles.Select(x => new FileMetadataResponse
                {
                    Id = x.FileMetadata.Id,
                    Filename = x.FileMetadata.Filename,
                    Path = x.FileMetadata.Path,
                    FileSize = x.FileMetadata.FileSize,
                    Extenstion = x.FileMetadata.Extenstion,
                    CopyPath = $"{copyPath}/{x.FileMetadata.Path}"
                }).ToList()
            })
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<List<BuildingResponse>> GetUserBuildingsAsync(GetUserBuildingsQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        return await context.Buildings
            .AsNoTracking()
            .Where(b => b.PersonId == CurrentPersonId)
            .OrderByDescending(b => b.Created)
            .Select(b => new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                CertificateDetails = b.CertificateDetails,
                Address = new AddressResponse
                {
                    Id = b.RegistrationAddress.Id,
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
                        .FirstOrDefault(),
                    StreetAndNumber = b.RegistrationAddress.StreetAndNumber
                },
                Files = b.BuildingFiles.Select(x => new FileMetadataResponse
                {
                    Id = x.FileMetadata.Id,
                    Filename = x.FileMetadata.Filename,
                    Path = x.FileMetadata.Path,
                    FileSize = x.FileMetadata.FileSize,
                    Extenstion = x.FileMetadata.Extenstion,
                    CopyPath = $"{copyPath}/{x.FileMetadata.Path}"
                }).ToList(),
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.Building)
                    .Select(a => new CoOwnerResponse
                    {
                        AssetCoOwnershipId = a.Id,
                        PersonId = a.PersonId,
                        FullName = TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.Firstname) + " " +
                            NameHelper.GetLastNameInitial(TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.Lastname)),
                        SocialCard = a.Person.SocialCard,
                        OwnershipPercentage = a.OwnershipPercentage
                    }).ToList()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        var requiredActionType = request.VerificationStatus.ToRequiredActionType();

        await permissionCheckerService.EnsureHasPermissionAsync(
            currentUserService.Id,
            InformationType.Building,
            requiredActionType,
            cancellationToken);

        var building = await context.Buildings
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Building), request.Id);

        building.VerificationStatus = request.VerificationStatus;

        await context.SaveChangesAsync(cancellationToken);
    }
}
