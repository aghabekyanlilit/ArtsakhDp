using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.MovablePropertyFiles;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Application.MovablePropertyFiles.Models.Commands;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application._Common.Extensions;

namespace ArtsakhApp.Application.MovableProperties;
public class MovablePropertyService(
    IApplicationDbContext context,
    IMovablePropertyFileService movablePropertyFileService,
    IAssetCoOwnershipService assetCoOwnershipService,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService) : IMovablePropertyService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Guid> CreateAsync(ParsedCreateMovablePropertyRequest request, CancellationToken cancellationToken)
    {
        var uploadedFileIdsMap = new Dictionary<MovablePropertyFileType, List<Guid>>();

        try
        {
            if (request.TechnicalPassportFileRequests != null && request.TechnicalPassportFileRequests.Count > 0)
            {
                uploadedFileIdsMap[MovablePropertyFileType.TechnicalPassport] =
                    await fileMetadataService.CreateFileMetadataEntriesAsync(request.TechnicalPassportFileRequests, cancellationToken);
            }

            if (request.OwnershipDocumentFileRequests != null && request.OwnershipDocumentFileRequests.Count > 0)
            {
                uploadedFileIdsMap[MovablePropertyFileType.OwnershipDocument] =
                    await fileMetadataService.CreateFileMetadataEntriesAsync(request.OwnershipDocumentFileRequests, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var personId = await context.People
                .AsNoTracking()
                .Where(x => x.Id == CurrentPersonId)
                .Select(x => x.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var movableProperty = new MovableProperty
            {
                PersonId = personId,
                Type = request.Type,
                Brand = request.Brand,
                BodyType = request.BodyType,
                ReleaseDate = request.ReleaseDate,
                VinCode = request.VinCode,
                RegistrationNumber = request.RegistrationNumber,
                VerificationStatus = VerificationStatus.Pending
            };

            await context.MovableProperties.AddAsync(movableProperty, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwnerIds != null && request.CoOwnerIds.Count > 0)
            {
                await HandleCoOwnershipsAsync(movableProperty, request.CoOwnerIds, cancellationToken);
            }

            foreach (var (fileType, fileIds) in uploadedFileIdsMap)
            {
                await HandleFilesAsync(movableProperty, fileIds, fileType, cancellationToken);
            }

            await context.CommitTransactionAsync();
            return movableProperty.Id;
        }
        catch (Exception ex)
        {
            var deleteTasks = uploadedFileIdsMap.Values
                .SelectMany(ids => ids)
                .Select(id => fileMetadataService.DeleteFileMetadataAsync(id, cancellationToken));

            await Task.WhenAll(deleteTasks);

            throw new RestApiResponseException($"Error while creating movable property: {ex.Message}");
        }
    }

    public async Task UpdateAsync(ParsedUpdateMovablePropertyRequest request, CancellationToken cancellationToken)
    {
        var uploadedFileIdsMap = new Dictionary<MovablePropertyFileType, List<Guid>>();

        bool hasDeletedFiles = request.DeletedFileMetadataIds?.Count > 0;

        try
        {
            if (request.TechnicalPassportFileRequests != null && request.TechnicalPassportFileRequests.Count > 0)
            {
                uploadedFileIdsMap[MovablePropertyFileType.TechnicalPassport] =
                    await fileMetadataService.CreateFileMetadataEntriesAsync(request.TechnicalPassportFileRequests, cancellationToken);
            }

            if (request.OwnershipDocumentFileRequests != null && request.OwnershipDocumentFileRequests.Count > 0)
            {
                uploadedFileIdsMap[MovablePropertyFileType.OwnershipDocument] =
                    await fileMetadataService.CreateFileMetadataEntriesAsync(request.OwnershipDocumentFileRequests, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var movableProperty = await context.MovableProperties
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(MovableProperty));

            await UpdateMovablePropertyDetailsAsync(request, movableProperty, cancellationToken);

            if (request.CoOwnerIds != null)
            {
                await UpdateCoOwnersAsync(movableProperty.Id, request.CoOwnerIds, cancellationToken);
            }

            if (hasDeletedFiles)
            {
                await DeleteFilesAsync(request.Id, request.DeletedFileMetadataIds ?? [], cancellationToken);
            }

            foreach (var (fileType, fileIds) in uploadedFileIdsMap)
            {
                await HandleFilesAsync(movableProperty, fileIds, fileType, cancellationToken);
            }

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            var deleteTasks = uploadedFileIdsMap.Values
                .SelectMany(ids => ids)
                .Select(id => fileMetadataService.DeleteFileMetadataAsync(id, cancellationToken));

            await Task.WhenAll(deleteTasks);

            throw new RestApiResponseException($"Error while creating movable property: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(MovableProperty movableProperty, List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
        var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipCommand
        {
            AssetId = movableProperty.Id,
            AssetType = AssetType.MovableProperty,
            CoOwnerIds = coOwnerIds
        };

        await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
    }

    private async Task HandleFilesAsync(MovableProperty movableProperty, List<Guid> fileMetadataIds, MovablePropertyFileType fileType, CancellationToken cancellationToken)
    {
        var createMovablePropertyFileRequest = new CreateMovablePropertyFilesCommand
        {
            MovablePropertyId = movableProperty.Id,
            FileMetadataIds = fileMetadataIds,
            FileType = fileType
        };

        await movablePropertyFileService.CreateMovablePropertyFilesAsync(createMovablePropertyFileRequest, cancellationToken);
    }

    private async Task UpdateMovablePropertyDetailsAsync(ParsedUpdateMovablePropertyRequest request, MovableProperty movableProperty, CancellationToken cancellationToken)
    {
        movableProperty.Type = request.Type;
        movableProperty.Brand = request.Brand;
        movableProperty.BodyType = request.BodyType;
        movableProperty.ReleaseDate = request.ReleaseDate;
        movableProperty.VinCode = request.VinCode;
        movableProperty.RegistrationNumber = request.RegistrationNumber;

        context.MovableProperties.Update(movableProperty);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task UpdateCoOwnersAsync(Guid movablePropertyId, List<Guid> newCoOwnerIds, CancellationToken cancellationToken)
    {
        var existingCoOwnerIds = await context.AssetCoOwnerships
            .Where(x => x.AssetId == movablePropertyId)
            .Select(x => x.PersonId)
            .ToListAsync(cancellationToken);

        var toAdd = newCoOwnerIds.Except(existingCoOwnerIds).ToList();
        var toRemove = existingCoOwnerIds.Except(newCoOwnerIds).ToList();

        if (toRemove.Count != 0)
        {
            var deleteRequest = new DeleteAssetCoOwnershipCommand
            {
                AssetId = movablePropertyId,
                AssetType = AssetType.MovableProperty,
                CoOwnerIds = toRemove
            };
            await assetCoOwnershipService.DeleteAssetCoOwnershipsAsync(deleteRequest, cancellationToken);
        }

        if (toAdd.Count != 0)
        {
            var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipCommand
            {
                AssetId = movablePropertyId,
                AssetType = AssetType.MovableProperty,
                CoOwnerIds = toAdd
            };
            await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
        }
    }

    private async Task DeleteFilesAsync(Guid movablePropertyId, List<Guid> deletedFileMetadataIds, CancellationToken cancellationToken)
    {
        if (deletedFileMetadataIds?.Count > 0)
        {
            var deleteRequest = new DeleteMovablePropertyFilesCommand
            {
                MovablePropertyId = movablePropertyId,
                FileMetadataIds = deletedFileMetadataIds
            };

            await movablePropertyFileService.DeleteMovablePropertyFilesAsync(deleteRequest, cancellationToken);
        }
    }

    public async Task<MovablePropertyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var movableProperty = await context.MovableProperties
            .AsNoTracking()
            .Where(mp => mp.Id == id)
            .Select(mp => new
            {
                mp.Id,
                mp.Type,
                mp.Brand,
                mp.BodyType,
                mp.ReleaseDate,
                mp.VinCode,
                mp.RegistrationNumber,
                Files = mp.MovablePropertyFiles.Select(f => new
                {
                    f.Id,
                    f.FileType,
                    f.FileMetadata.Filename,
                    f.FileMetadata.Path,
                    f.FileMetadata.FileSize,
                    f.FileMetadata.Extenstion
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(MovableProperty));

        var technicalPassportFiles = movableProperty.Files
            .Where(f => f.FileType == MovablePropertyFileType.TechnicalPassport)
            .Select(f => new FileMetadataResponse
            {
                Id = f.Id,
                Filename = f.Filename,
                Path = f.Path,
                FileSize = f.FileSize,
                Extenstion = f.Extenstion,
                CopyPath = $"{copyPath}/{f.Path}"
            }).ToList();

        var ownershipDocumentFiles = movableProperty.Files
            .Where(f => f.FileType == MovablePropertyFileType.OwnershipDocument)
            .Select(f => new FileMetadataResponse
            {
                Id = f.Id,
                Filename = f.Filename,
                Path = f.Path,
                FileSize = f.FileSize,
                Extenstion = f.Extenstion,
                CopyPath = $"{copyPath}/{f.Path}"
            }).ToList();

        return new MovablePropertyResponse
        {
            Id = movableProperty.Id,
            Type = movableProperty.Type,
            Brand = movableProperty.Brand,
            BodyType = movableProperty.BodyType,
            ReleaseDate = movableProperty.ReleaseDate,
            VinCode = movableProperty.VinCode,
            RegistrationNumber = movableProperty.RegistrationNumber,
            TechnicalPassportFiles = technicalPassportFiles,
            OwnershipDocumentFiles = ownershipDocumentFiles
        };
    }

    public async Task<PaginatedList<MovablePropertyResponse>> GetAllPaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return await context.MovableProperties
            .AsNoTracking()
            .Include(x => x.MovablePropertyFiles)
                .ThenInclude(f => f.FileMetadata)
            .OrderByDescending(b => b.Created)
            .Select(b => new MovablePropertyResponse
            {
                Id = b.Id,
                Type = b.Type,
                Brand = b.Brand,
                BodyType = b.BodyType,
                ReleaseDate = b.ReleaseDate,
                VinCode = b.VinCode,
                RegistrationNumber = b.RegistrationNumber,
                TechnicalPassportFiles = MapToFileMetadataResponse(
                    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.TechnicalPassport),
                    copyPath
                ),
                OwnershipDocumentFiles = MapToFileMetadataResponse(
                    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.OwnershipDocument),
                    copyPath
                )
            })
           .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }

    public async Task<List<MovablePropertyResponse>> GetUserMovablePropertiesAsync(GetUserMovablePropertiesQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        return await context.MovableProperties
            .AsNoTracking()
            .Where(b => b.PersonId == CurrentPersonId)
            .Include(x => x.MovablePropertyFiles)
                .ThenInclude(f => f.FileMetadata)
            .OrderByDescending(b => b.Created)
            .Select(b => new MovablePropertyResponse
            {
                Id = b.Id,
                Type = b.Type,
                Brand = b.Brand,
                BodyType = b.BodyType,
                ReleaseDate = b.ReleaseDate,
                VinCode = b.VinCode,
                RegistrationNumber = b.RegistrationNumber,
                TechnicalPassportFiles = MapToFileMetadataResponse(
                    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.TechnicalPassport),
                    copyPath
                ),
                OwnershipDocumentFiles = MapToFileMetadataResponse(
                    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.OwnershipDocument),
                    copyPath
                ),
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

    private static List<FileMetadataResponse> MapToFileMetadataResponse(IEnumerable<MovablePropertyFile> files, string copyPath)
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
        var requiredActionType = request.VerificationStatus.ToRequiredActionType();

        await permissionCheckerService.EnsureHasPermissionAsync(
            currentUserService.Id,
            InformationType.MovableProperty,
            requiredActionType,
            cancellationToken);

        var movableProperty = await context.MovableProperties
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(MovableProperty), request.Id);

        movableProperty.VerificationStatus = request.VerificationStatus;

        await context.SaveChangesAsync(cancellationToken);
    }
}

