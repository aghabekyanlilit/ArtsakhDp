using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.LandFiles;
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.LandFiles.Models.Commands;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application.PermissionChecker;

namespace ArtsakhApp.Application.Lands;
public class LandService(
    IApplicationDbContext context,
    IAddressService addressService,
    ILandFileService landFileService,
    IAssetCoOwnershipService assetCoOwnershipService,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService) : ILandService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Guid> CreateAsync(ParsedCreateLandRequest request, CancellationToken cancellationToken)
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

            var address = await addressService.UpsertAddressAsync(request.Address, false, cancellationToken);

            var land = new Land
            {
                PersonId = personId,
                LandType = request.LandType,
                Area = request.Area,
                AddressId = address.Id,
                VerificationStatus = VerificationStatus.Pending,
            };

            await context.Lands.AddAsync(land, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwnerIds?.Count > 0)
            {
                await HandleCoOwnershipsAsync(land, request.CoOwnerIds, cancellationToken);
            }

            if (hasFiles)
            {
                await HandleFilesAsync(land, uploadedFileIds, cancellationToken);
            }

            await context.CommitTransactionAsync();
            return land.Id;
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating land: {ex.Message}");
        }
    }

    public async Task UpdateAsync(ParsedUpdateLandRequest request, CancellationToken cancellationToken)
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

            var land = await context.Lands
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(Land));

            await UpdateLandDetailsAsync(request, land, cancellationToken);

            if (request.Address != null)
            {
                await addressService.UpsertAddressAsync(request.Address, false, cancellationToken);
            }

            if (request.CoOwnerIds != null)
            {
                await UpdateCoOwnersAsync(land.Id, request.CoOwnerIds, cancellationToken);
            }

            if (hasDeleted || hasNewFiles)
            {
                await UpdateFilesAsync(land, uploadedFileIds, request.DeletedFileMetadataIds ?? [], cancellationToken);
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

            throw new RestApiResponseException($"Error while creating land: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(Land land, List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
        var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipCommand
        {
            AssetId = land.Id,
            AssetType = AssetType.Land,
            CoOwnerIds = coOwnerIds
        };

        await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
    }

    private async Task HandleFilesAsync(Land land, List<Guid> fileMetadataIds, CancellationToken cancellationToken)
    {
        var createBuildingFileRequest = new CreateLandFilesCommand
        {
            LandId = land.Id,
            FileMetadataIds = fileMetadataIds
        };

        await landFileService.CreateLandFilesAsync(createBuildingFileRequest, cancellationToken);
    }

    private async Task UpdateLandDetailsAsync(ParsedUpdateLandRequest request, Land land, CancellationToken cancellationToken)
    {
        land.LandType = request.LandType;
        land.Area = request.Area;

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

    private async Task UpdateFilesAsync(
        Land land,
        List<Guid> newFileMetadataIds,
        List<Guid> deletedFileMetadataIds,
        CancellationToken cancellationToken)
    {
        if (deletedFileMetadataIds?.Count > 0)
        {
            var deleteRequest = new DeleteLandFilesCommand
            {
                LandId = land.Id,
                FileMetadataIds = deletedFileMetadataIds
            };
            await landFileService.DeleteLandFilesAsync(deleteRequest, cancellationToken);
        }

        if (newFileMetadataIds?.Count > 0)
        {
            var addRequest = new CreateLandFilesCommand
            {
                LandId = land.Id,
                FileMetadataIds = newFileMetadataIds
            };
            await landFileService.CreateLandFilesAsync(addRequest, cancellationToken);
        }
    }

    public async Task<LandResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var land = await context.Lands
            .AsNoTracking()
            .Where(l => l.Id == id)
            .Select(l => new LandResponse
            {
                Id = l.Id,
                LandType = l.LandType,
                Area = l.Area,
                Address = new AddressResponse
                {
                    Id = l.Address.Id,
                    RepublicId = l.Address.RepublicId,
                    ProvinceId = l.Address.ProvinceId,
                    CommunityId = l.Address.CommunityId,
                    StreetAndNumber = l.Address.StreetAndNumber
                },
                Files = l.LandFiles.Select(f => new FileMetadataResponse
                {
                    Id = f.FileMetadata.Id,
                    Filename = f.FileMetadata.Filename,
                    Path = f.FileMetadata.Path,
                    FileSize = f.FileMetadata.FileSize,
                    Extenstion = f.FileMetadata.Extenstion,
                    CopyPath = $"{copyPath}/{f.FileMetadata.Path}"
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Land));

        return land;
    }

    public async Task<PaginatedList<LandResponse>> GetAllPaginatedAsync(GetPaginatedLandsQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;

        return await context.Lands
            .AsNoTracking()
            .OrderByDescending(b => b.Created)
            .Select(b => new LandResponse
            {
                Id = b.Id,
                LandType = b.LandType,
                Area = b.Area,
                Address = new AddressResponse
                {
                    Id = b.Address.Id,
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
                    StreetAndNumber = b.Address.StreetAndNumber
                },
                Files = b.LandFiles.Select(x => new FileMetadataResponse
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

    public async Task<List<LandResponse>> GetUserLandsAsync(GetUserLandsQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        return await context.Lands
            .AsNoTracking()
            .Where(b => b.PersonId == CurrentPersonId)
            .OrderByDescending(b => b.Created)
            .Select(b => new LandResponse
            {
                Id = b.Id,
                LandType = b.LandType,
                Area = b.Area,
                Address = new AddressResponse
                {
                    Id = b.Address.Id,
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
                    StreetAndNumber = b.Address.StreetAndNumber
                },
                Files = b.LandFiles.Select(x => new FileMetadataResponse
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

        var land = await context.Lands
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken) 
            ?? throw new NotFoundException(nameof(Land), request.Id);

        land.VerificationStatus = request.VerificationStatus;

        await context.SaveChangesAsync(cancellationToken);
    }
}
