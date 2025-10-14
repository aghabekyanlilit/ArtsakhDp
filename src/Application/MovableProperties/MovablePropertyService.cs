using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Application.MovablePropertyFiles;
using ArtsakhApp.Application.MovablePropertyFiles.Models.Commands;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public class MovablePropertyService(
    IApplicationDbContext context,
    IMovablePropertyFileService movablePropertyFileService,
    IAssetCoOwnershipService assetCoOwnershipService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IPermissionCheckerService permissionCheckerService,
    IVerificationStatusHistoryService verificationStatusHistoryService,
    ICodeGenerator codeGenerator) : IMovablePropertyService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Guid> CreateAsync(CreateMovablePropertyCommand request, CancellationToken cancellationToken)
    {
        //var uploadedFileIdsMap = new Dictionary<MovablePropertyFileType, List<Guid>>();

        try
        {
            //    if (request.TechnicalPassportFileRequests != null && request.TechnicalPassportFileRequests.Count > 0)
            //    {
            //        uploadedFileIdsMap[MovablePropertyFileType.TechnicalPassport] =
            //            await fileMetadataService.CreateFileMetadataEntriesAsync(request.TechnicalPassportFileRequests, cancellationToken);
            //    }

            //    if (request.OwnershipDocumentFileRequests != null && request.OwnershipDocumentFileRequests.Count > 0)
            //    {
            //        uploadedFileIdsMap[MovablePropertyFileType.OwnershipDocument] =
            //            await fileMetadataService.CreateFileMetadataEntriesAsync(request.OwnershipDocumentFileRequests, cancellationToken);
            //    }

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

            var releaseDate = DateTime.TryParse(request.ReleaseDate, out var dt) ? dt : (DateTime?)null;

            var movableProperty = new MovableProperty
            {
                PersonId = request.LegalPersonId == null ? CurrentPersonId : null,
                LegalPersonId = request.LegalPersonId,
                Type = request.Type,
                Brand = request.Brand,
                BodyType = request.BodyType,
                ReleaseDate = releaseDate,
                VinCode = request.VinCode,
                RegistrationNumber = request.RegistrationNumber,
                HasCertificateFiles = request.HasCertificateFiles,
                HasTechnicalPassportFiles = request.HasTechnicalPassportFiles,
                VerificationStatus = VerificationStatus.Pending,
                Code = await codeGenerator.GenerateNextCodeAsync<MovableProperty>()
            };

            await context.MovableProperties.AddAsync(movableProperty, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwnerIds != null && request.CoOwnerIds.Count > 0)
            {
                await HandleCoOwnershipsAsync(movableProperty, request.CoOwnerIds, cancellationToken);
            }

            //foreach (var (fileType, fileIds) in uploadedFileIdsMap)
            //{
            //    await HandleFilesAsync(movableProperty, fileIds, fileType, cancellationToken);
            //}

            await context.CommitTransactionAsync();
            return movableProperty.Id;
        }
        catch (Exception ex)
        {
            //var ids = uploadedFileIdsMap.Values.SelectMany(ids => ids);

            //foreach (var id in ids)
            //{
            //    await fileMetadataService.DeleteFileMetadataAsync(id, cancellationToken);
            //}

            throw new RestApiResponseException($"Error while creating movable property: {ex.Message}");
        }
    }

    public async Task UpdateAsync(UpdateMovablePropertyCommand request, CancellationToken cancellationToken)
    {
        //var uploadedFileIdsMap = new Dictionary<MovablePropertyFileType, List<Guid>>();

        //bool hasDeletedFiles = request.DeletedFileMetadataIds?.Count > 0;

        try
        {
            //if (request.TechnicalPassportFileRequests != null && request.TechnicalPassportFileRequests.Count > 0)
            //{
            //    uploadedFileIdsMap[MovablePropertyFileType.TechnicalPassport] =
            //        await fileMetadataService.CreateFileMetadataEntriesAsync(request.TechnicalPassportFileRequests, cancellationToken);
            //}

            //if (request.OwnershipDocumentFileRequests != null && request.OwnershipDocumentFileRequests.Count > 0)
            //{
            //    uploadedFileIdsMap[MovablePropertyFileType.OwnershipDocument] =
            //        await fileMetadataService.CreateFileMetadataEntriesAsync(request.OwnershipDocumentFileRequests, cancellationToken);
            //}

            await context.BeginTransactionAsync();

            var movableProperty = await context.MovableProperties
                .Include(mp => mp.LegalPerson)
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(MovableProperty));

            var currentPersonId = currentUserService.PersonId;

            bool hasEditPermission = false;

            if (currentUserService.IsInRole(Roles.SuperAdmin))
            {
                hasEditPermission = true;
            }

            else if (currentPersonId != null)
            {
                if (movableProperty.PersonId == currentPersonId)
                {
                    hasEditPermission = movableProperty.VerificationStatus is VerificationStatus.None or VerificationStatus.Pending;
                }

                else if (movableProperty.LegalPersonId.HasValue &&
                         movableProperty.LegalPerson != null &&
                         movableProperty.LegalPerson.PersonId == currentPersonId)
                {
                    hasEditPermission = movableProperty.VerificationStatus is VerificationStatus.None or VerificationStatus.Pending;
                }
            }

            if (!hasEditPermission)
            {
                await permissionCheckerService.EnsureHasPermissionAsync(
                    InformationType.MovableProperty,
                    ActionType.Edit,
                    cancellationToken);
            }

            await UpdateMovablePropertyDetailsAsync(request, movableProperty, cancellationToken);

            if (request.CoOwnerIds != null)
            {
                await UpdateCoOwnersAsync(movableProperty.Id, request.CoOwnerIds, cancellationToken);
            }

            //if (hasDeletedFiles)
            //{
            //    await DeleteFilesAsync(request.Id, request.DeletedFileMetadataIds ?? [], cancellationToken);
            //}

            //foreach (var (fileType, fileIds) in uploadedFileIdsMap)
            //{
            //    await HandleFilesAsync(movableProperty, fileIds, fileType, cancellationToken);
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

            throw new RestApiResponseException($"Error while creating movable property: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(MovableProperty movableProperty, List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
        var existingCount = await context.AssetCoOwnerships
           .CountAsync(x => x.AssetId == movableProperty.Id && x.AssetType == AssetType.MovableProperty, cancellationToken);

        var total = existingCount + coOwnerIds.Count;
        if (total > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a movableProperty.");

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

    private async Task UpdateMovablePropertyDetailsAsync(UpdateMovablePropertyCommand request, MovableProperty movableProperty, CancellationToken cancellationToken)
    {
        var releaseDate = DateTime.TryParse(request.ReleaseDate, out var dt) ? dt : (DateTime?)null;

        movableProperty.Type = request.Type;
        movableProperty.Brand = request.Brand;
        movableProperty.BodyType = request.BodyType;
        movableProperty.ReleaseDate = releaseDate;
        movableProperty.VinCode = request.VinCode;
        movableProperty.RegistrationNumber = request.RegistrationNumber;
        movableProperty.HasCertificateFiles = request.HasCertificateFiles;
        movableProperty.HasTechnicalPassportFiles = request.HasTechnicalPassportFiles;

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

        var totalAfterChange = existingCoOwnerIds.Count - toRemove.Count + toAdd.Count;
        if (totalAfterChange > ConstantVariables.MaxCoOwnersPerAsset)
            throw new RestApiResponseException($"You can attach up to {ConstantVariables.MaxCoOwnersPerAsset} co-owners to a movableProperty.");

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

    public async Task<MovablePropertyResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(language);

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
                mp.HasCertificateFiles,
                mp.HasTechnicalPassportFiles,
                mp.VerificationStatus,
                PersonOwnerTranslations = mp.Person != null ? mp.Person.PersonTranslations : mp.LegalPerson.Person.PersonTranslations,
                PersonOwnerSocialCard = mp.Person != null ? mp.Person.SocialCard : mp.LegalPerson.Person.SocialCard,

                LegalPersonOwnerName = mp.LegalPerson != null ? mp.LegalPerson.Name : null,
                LegalPersonOwnerCode = mp.LegalPerson != null ? mp.LegalPerson.TaxNumber : null,
                //Files = mp.MovablePropertyFiles.Select(f => new
                //{
                //    f.Id,
                //    f.FileType,
                //    f.FileMetadata.Filename,
                //    f.FileMetadata.Path,
                //    f.FileMetadata.FileSize,
                //    f.FileMetadata.Extenstion
                //}).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(MovableProperty));

        var coOwnersData = await context.AssetCoOwnerships
             .AsNoTracking()
             .Where(a => a.AssetId == id && a.AssetType == AssetType.MovableProperty)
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

        //var technicalPassportFiles = movableProperty.Files
        //    .Where(f => f.FileType == MovablePropertyFileType.TechnicalPassport)
        //    .Select(f => new FileMetadataResponse
        //    {
        //        Id = f.Id,
        //        Filename = f.Filename,
        //        Path = f.Path,
        //        FileSize = f.FileSize,
        //        Extenstion = f.Extenstion,
        //        CopyPath = $"{copyPath}/{f.Path}"
        //    }).ToList();

        //var ownershipDocumentFiles = movableProperty.Files
        //    .Where(f => f.FileType == MovablePropertyFileType.OwnershipDocument)
        //    .Select(f => new FileMetadataResponse
        //    {
        //        Id = f.Id,
        //        Filename = f.Filename,
        //        Path = f.Path,
        //        FileSize = f.FileSize,
        //        Extenstion = f.Extenstion,
        //        CopyPath = $"{copyPath}/{f.Path}"
        //    }).ToList();

        string? ownerFullName = null;
        string? ownerSocialCard = null;

        if (movableProperty.PersonOwnerTranslations != null)
        {
            ownerFullName = TranslationHelper.GetLocalizedValue(movableProperty.PersonOwnerTranslations, langCode, t => t.FirstName)
                             + " " +
                             TranslationHelper.GetLocalizedValue(movableProperty.PersonOwnerTranslations, langCode, t => t.LastName);
            ownerSocialCard = movableProperty.PersonOwnerSocialCard;
        }

        if (movableProperty.LegalPersonOwnerName != null)
        {
            ownerFullName += movableProperty.LegalPersonOwnerCode != null
                    ? $" ({movableProperty.LegalPersonOwnerName} - {movableProperty.LegalPersonOwnerCode})"
                    : $" ({movableProperty.LegalPersonOwnerName})";
        }

        return new MovablePropertyResponse
        {
            Id = movableProperty.Id,
            Type = movableProperty.Type,
            Brand = movableProperty.Brand,
            BodyType = movableProperty.BodyType,
            ReleaseDate = movableProperty.ReleaseDate,
            VinCode = movableProperty.VinCode,
            RegistrationNumber = movableProperty.RegistrationNumber,
            HasCertificateFiles = movableProperty.HasCertificateFiles,
            HasTechnicalPassportFiles = movableProperty.HasTechnicalPassportFiles,
            VerificationStatus = movableProperty.VerificationStatus,
            OwnerFullName = ownerFullName,
            OwnerSocialCard = ownerSocialCard,
            CoOwners = coOwners
        };
    }

    public async Task<PaginatedList<MovablePropertyInfoResponse>> GetAllPaginatedAsync(
        GetPaginatedMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(query.Language);

        var movablePropertiesQueryable = context.MovableProperties
          .AsNoTracking()
          .Include(mp => mp.Person)
              .ThenInclude(p => p.PersonTranslations)
          .Include(b => b.LegalPerson)
          .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.Brand))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Brand!.Contains(query.Brand));

        if (!string.IsNullOrWhiteSpace(query.BodyType))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.BodyType!.Contains(query.BodyType));

        if (DateTime.TryParse(query.ReleaseDateStart, out var startDate))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.ReleaseDate >= startDate.Date);

        if (DateTime.TryParse(query.ReleaseDateEnd, out var endDate))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.ReleaseDate <= endDate.Date);

        if (!string.IsNullOrWhiteSpace(query.VinCode))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.VinCode!.Contains(query.VinCode));

        if (!string.IsNullOrWhiteSpace(query.RegistrationNumber))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.RegistrationNumber!.Contains(query.RegistrationNumber));

        if (query.Type.HasValue)
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Type == query.Type);

        if (query.VerificationStatus != VerificationStatus.None)
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        var assetType = AssetType.MovableProperty;

        var queryable = movablePropertiesQueryable
             .OrderByDescending(b => b.Created)
             .Select(b => new
             {
                 Property = b,
                 FirstCoOwnerSocialCard = context.AssetCoOwnerships
                     .Where(a => a.AssetId == b.Id && a.AssetType == assetType)
                     .OrderBy(a => a.Created)
                     .Select(a => a.Person.SocialCard)
                     .FirstOrDefault(),
                 AdditionalCoOwnerCount = Math.Max(
                     context.AssetCoOwnerships.Count(a => a.AssetId == b.Id && a.AssetType == assetType) - 1, 0)
             })
             .AsNoTracking();

        var list = await queryable.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new MovablePropertyInfoResponse
        {
            Id = x.Property.Id,
            Code = x.Property.Code,
            Type = x.Property.Type,
            Brand = x.Property.Brand,
            BodyType = x.Property.BodyType,
            ReleaseDate = x.Property.ReleaseDate,
            VinCode = x.Property.VinCode,
            RegistrationNumber = x.Property.RegistrationNumber,
            VerificationStatus = x.Property.VerificationStatus,
            HasCertificateFiles = x.Property.HasCertificateFiles,
            HasTechnicalPassportFiles = x.Property.HasTechnicalPassportFiles,
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount,
            OwnerFullName = x.Property.LegalPerson != null ? x.Property.LegalPerson.Name
                : TranslationHelper.GetLocalizedValue(x.Property.Person.PersonTranslations, langCode, t => t.FirstName)
                + " " +
                TranslationHelper.GetLocalizedValue(x.Property.Person.PersonTranslations, langCode, t => t.LastName),
        }).ToList();

        return new PaginatedList<MovablePropertyInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task<List<MovablePropertyResponse>> GetUserMovablePropertiesAsync(
        GetUserMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var movablePropertiesQuery = context.MovableProperties.AsNoTracking();

        if (query.LegalPersonId.HasValue)
        {
            movablePropertiesQuery = movablePropertiesQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            var personId = query.PersonId ?? CurrentPersonId;

            movablePropertiesQuery = movablePropertiesQuery.Where(b =>
                b.PersonId == personId);
        }

        var movables = await movablePropertiesQuery
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                b.Code,
                //MovablePropertyFiles = b.MovablePropertyFiles.Select(f => new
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
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.MovableProperty)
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

        var result = movables.Select(b => new MovablePropertyResponse
        {
            Id = b.Id,
            Type = b.Type,
            Brand = b.Brand,
            BodyType = b.BodyType,
            ReleaseDate = b.ReleaseDate,
            VinCode = b.VinCode,
            RegistrationNumber = b.RegistrationNumber,
            HasCertificateFiles = b.HasCertificateFiles,
            HasTechnicalPassportFiles = b.HasTechnicalPassportFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            // Map files if you want
            //TechnicalPassportFiles = MapToFileMetadataResponse(
            //    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.TechnicalPassport).Select(x => x.FileMetadata),
            //    copyPath
            //),
            //OwnershipDocumentFiles = MapToFileMetadataResponse(
            //    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.OwnershipDocument).Select(x => x.FileMetadata),
            //    copyPath
            //),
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
        var movableProperty = await context.MovableProperties
           .FirstOrDefaultAsync(x => x.Id == request.EntityId, cancellationToken)
           ?? throw new NotFoundException(nameof(MovableProperty), request.EntityId);

        var oldStatus = movableProperty.VerificationStatus;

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
                            InformationType.MovableProperty,
                            new[] { oldStatus.ToRequiredActionType(), ActionType.Reject },
                            cancellationToken);
                }
                else
                {
                    var requiredActionType = oldStatus.GetRequiredActionType(newStatus);

                    await permissionCheckerService.EnsureHasPermissionAsync(
                        InformationType.MovableProperty,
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
            movableProperty.Id,
            VerificationEntityType.MovableProperty,
            oldStatus,
            request.NewStatus,
            request.Comment,
            cancellationToken);

        movableProperty.VerificationStatus = request.NewStatus;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<CoOwnedMovablePropertyResponse>> GetCoOwnedMovablePropertiesAsync(
        GetCoOwnedMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId ?? CurrentPersonId;

        var coOwnedMovableIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.MovableProperty)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedMovableIds.Count == 0)
            return new List<CoOwnedMovablePropertyResponse>();

        var movables = await context.MovableProperties
            .AsNoTracking()
            .Where(b => coOwnedMovableIds.Contains(b.Id))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                OwnerId = b.LegalPersonId ?? b.PersonId,
                OwnerTranslations = b.Person != null ? b.Person.PersonTranslations : null,
                OwnerSocialCard = b.Person != null ? b.Person.SocialCard : null,
                LegalPersonName = b.LegalPerson != null ? b.LegalPerson.Name : null,
                LegalPersonTaxNumber = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
                MovablePropertyFiles = b.MovablePropertyFiles.Select(f => new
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
            .Where(a => coOwnedMovableIds.Contains(a.AssetId) && a.AssetType == AssetType.MovableProperty)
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

        return movables.Select(b =>
        {
            var coOwners = coOwnersGrouped.TryGetValue(b.Id, out var value)
                ? value.ToList()
                : new List<CoOwnerResponse>();

            return new CoOwnedMovablePropertyResponse
            {
                Id = b.Id,
                Type = b.Type,
                Brand = b.Brand,
                BodyType = b.BodyType,
                ReleaseDate = b.ReleaseDate,
                VinCode = b.VinCode,
                RegistrationNumber = b.RegistrationNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                HasTechnicalPassportFiles = b.HasTechnicalPassportFiles,
                VerificationStatus = b.VerificationStatus,
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId ?? Guid.Empty,
                    FullName = b.OwnerTranslations != null
                         ? TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName)
                         : b.LegalPersonName ?? string.Empty,
                    SocialCard = b.OwnerSocialCard ?? b.LegalPersonTaxNumber ?? string.Empty
                },
                CoOwners = coOwners,
                // Example mapping if you want:
                // TechnicalPassportFiles = MapToFileMetadataResponse(
                //     b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.TechnicalPassport).Select(x => x.FileMetadata),
                //     copyPath
                // ),
                // OwnershipDocumentFiles = MapToFileMetadataResponse(
                //     b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.OwnershipDocument).Select(x => x.FileMetadata),
                //     copyPath
                // )
            };
        }).ToList();
    }

    public async Task<List<MovablePropertyResponse>> GetFamilyMovablePropertiesAsync(
        GetFamilyMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);

        var familyIds = await context.PersonRelationships
          .AsNoTracking()
          .Where(r => r.FromPersonId == query.HeadPersonId)
          .Select(r => r.ToPersonId)
          .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var movables = await context.MovableProperties
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                b.Person.PersonTranslations,
                b.Code,
                //MovablePropertyFiles = b.MovablePropertyFiles.Select(f => new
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
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.MovableProperty)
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

        var result = movables.Select(b => new MovablePropertyResponse
        {
            Id = b.Id,
            Type = b.Type,
            Brand = b.Brand,
            BodyType = b.BodyType,
            ReleaseDate = b.ReleaseDate,
            VinCode = b.VinCode,
            RegistrationNumber = b.RegistrationNumber,
            HasCertificateFiles = b.HasCertificateFiles,
            HasTechnicalPassportFiles = b.HasTechnicalPassportFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            // Map files if you want
            //TechnicalPassportFiles = MapToFileMetadataResponse(
            //    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.TechnicalPassport).Select(x => x.FileMetadata),
            //    copyPath
            //),
            //OwnershipDocumentFiles = MapToFileMetadataResponse(
            //    b.MovablePropertyFiles.Where(x => x.FileType == MovablePropertyFileType.OwnershipDocument).Select(x => x.FileMetadata),
            //    copyPath
            //),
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

