using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.AssetCoOwnerships.Models;
using ArtsakhApp.Application.AssetCoOwnerships;
using ArtsakhApp.Application.BuildingFileBases;
using ArtsakhApp.Application.BuildingFileBases.Models;
using ArtsakhApp.Application.Buildings.Models;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Buildings.Responses;
using ArtsakhApp.Application.FileBases.Responses;
using Microsoft.AspNetCore.Http;
using ArtsakhApp.Application.FileBases;
using ArtsakhApp.Application._Common.Exceptions;

namespace ArtsakhApp.Application.Buildings;
public class BuildingService(
    IApplicationDbContext context,
    IAddressService addressService,
    IBuildingFileBaseService buildingFileBaseService,
    IAssetCoOwnershipService assetCoOwnershipService,
    IHttpContextAccessor httpContextAccessor, 
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserServiceProvider) : IBuildingService
{
    private Guid CurrentUserId => Guid.Parse(currentUserServiceProvider.Id ?? throw new NotFoundException("CurrentUser is null."));

    public async Task<Guid> CreateBuildingAsync(ParsedCreateBuildingRequest request, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = request.FileBaseRequests?.Count > 0;

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileBasesAsync(request.FileBaseRequests!, FileType.BuildingCertificate, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var personId = await context.People
                .AsNoTracking()
                .Where(x => x.Id == CurrentUserId)
                .Select(x => x.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var (addressId, addressBrief) = await addressService.CreateAddressAsync(request.RegistrationAddress, cancellationToken);

            var building = new Building
            {
                PersonId = personId,
                BuildingType = request.BuildingType,
                Area = request.Area,
                CertificateNumber = request.CertificateNumber,
                CertificateDetails = request.CertificateDetails,
                RegistrationAddressId = addressId,
                RegistrationBrief = addressBrief
            };

            await context.Buildings.AddAsync(building, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwnerIds?.Count > 0)
            {
                await HandleCoOwnershipsAsync(building, request.CoOwnerIds, cancellationToken);
            }

            if (hasFiles)
            {
                await HandleFileBasesAsync(building, uploadedFileIds, cancellationToken);
            }

            await context.CommitTransactionAsync();
            return building.Id;
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileBaseAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    public async Task UpdateBuildingAsync(ParsedUpdateBuildingRequest request, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasNewFiles = request.FileBaseRequests?.Count > 0;
        bool hasDeleted = request.DeletedFileBaseIds?.Count > 0;

        try
        {
            if (hasNewFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileBasesAsync(request.FileBaseRequests!, FileType.BuildingCertificate, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var building = await context.Buildings
                .Include(x => x.CoOwners)
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException("Building not found");

            await UpdateAddressAsync(request, building, cancellationToken);
            await UpdateBuildingDetailsAsync(request, building, cancellationToken);

            if (request.CoOwnerIds != null)
            {
                await UpdateCoOwnersAsync(building, request.CoOwnerIds, cancellationToken);
            }

            if (hasDeleted || hasNewFiles)
            {
                await UpdateFileBasesAsync(building, uploadedFileIds, request.DeletedFileBaseIds ?? [], cancellationToken);
            }

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileBaseAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    private async Task HandleCoOwnershipsAsync(Building building, List<Guid> coOwnerIds, CancellationToken cancellationToken)
    {
        var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipRequest
        {
            AssetId = building.Id,
            AssetType = AssetType.Building,
            CoOwnerIds = coOwnerIds
        };

        await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
    }

    private async Task HandleFileBasesAsync(Building building, List<Guid> fileBaseIds, CancellationToken cancellationToken)
    {
        var createBuildingFileBaseRequest = new CreateBuildingFileBasesRequest
        {
            BuildingId = building.Id,
            FileBaseIds = fileBaseIds
        };

        await buildingFileBaseService.CreateBuildingFileBasesAsync(createBuildingFileBaseRequest, cancellationToken);
    }

    private async Task UpdateAddressAsync(ParsedUpdateBuildingRequest request, Building building, CancellationToken cancellationToken)
    {
        if (request.RegistrationAddress != null)
        {
            var addressBrief = await addressService.UpdateAddressAsync(request.RegistrationAddress, cancellationToken);
            building.RegistrationBrief = addressBrief;
        }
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

    private async Task UpdateCoOwnersAsync(Building building, List<Guid> newCoOwnerIds, CancellationToken cancellationToken)
    {
        var existingCoOwnerIds = building.CoOwners.Select(p => p.Id).ToList();

        var toAdd = newCoOwnerIds.Except(existingCoOwnerIds).ToList();
        var toRemove = existingCoOwnerIds.Except(newCoOwnerIds).ToList();

        if (toRemove.Count != 0)
        {
            var deleteRequest = new DeleteAssetCoOwnershipRequest
            {
                AssetId = building.Id,
                AssetType = AssetType.Building,
                CoOwnerIds = toRemove
            };
            await assetCoOwnershipService.DeleteAssetCoOwnershipsAsync(deleteRequest, cancellationToken);
        }

        if (toAdd.Count != 0)
        {
            var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipRequest
            {
                AssetId = building.Id,
                AssetType = AssetType.Building,
                CoOwnerIds = toAdd
            };
            await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
        }
    }

    private async Task UpdateFileBasesAsync(
        Building building,
        List<Guid> newFileBaseIds,
        List<Guid> deletedFileBaseIds,
        CancellationToken cancellationToken)
    {
        if (deletedFileBaseIds?.Count > 0)
        {
            var deleteRequest = new DeleteBuildingFileBasesRequest
            {
                BuildingId = building.Id,
                FileBaseIds = deletedFileBaseIds
            };
            await buildingFileBaseService.DeleteBuildingFileBasesAsync(deleteRequest, cancellationToken);
        }

        if (newFileBaseIds?.Count > 0)
        {
            var addRequest = new CreateBuildingFileBasesRequest
            {
                BuildingId = building.Id,
                FileBaseIds = newFileBaseIds
            };
            await buildingFileBaseService.CreateBuildingFileBasesAsync(addRequest, cancellationToken);
        }
    }

    public async Task<BuildingResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var building = await context.Buildings
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException("Building not found");

        var httpContextRequest = httpContextAccessor.HttpContext?.Request;
        var baseUri = $"{httpContextRequest?.Scheme}://{httpContextRequest?.Host}";

        var copyPath = $"{baseUri}/api/FileBases/download";

        var response = new BuildingResponse
        {
            Id = building.Id,
            BuildingType = building.BuildingType,
            Area = building.Area,
            RegistrationBrief = building.RegistrationBrief,
            CertificateNumber = building.CertificateNumber,
            CertificateDetails = building.CertificateDetails,
            FileBases = [.. building.BuildingFileBases.Select(x => new FileMetadataResponse
            {
                Filename = x.FileBase.Filename,
                Path = x.FileBase.Path,
                FileSize = x.FileBase.FileSize,
                Extenstion = x.FileBase.Extenstion,
                CopyPath = $"{copyPath}/{x.FileBase.Path}"
            })],
        };

        return response;
    }

    public async Task<PaginatedList<BuildingResponse>> GetAllPaginatedAsync(PaginatedQuery query, CancellationToken cancellationToken)
    {
        var httpContextRequest = httpContextAccessor.HttpContext?.Request;
        var baseUri = $"{httpContextRequest?.Scheme}://{httpContextRequest?.Host}";

        var copyPath = $"{baseUri}/api/FileBases/download-by-path";

        return await context.Buildings
            .AsNoTracking()
            .OrderByDescending(b => b.Created)
            .Select(b => new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                RegistrationBrief = b.RegistrationBrief,
                CertificateNumber = b.CertificateNumber,
                CertificateDetails = b.CertificateDetails,
                FileBases = b.BuildingFileBases.Select(x => new FileMetadataResponse
                {
                    Filename = x.FileBase.Filename,
                    Path = x.FileBase.Path,
                    FileSize = x.FileBase.FileSize,
                    Extenstion = x.FileBase.Extenstion,
                    CopyPath = $"{copyPath}?path={Uri.EscapeDataString(x.FileBase.Path)}"
                }).ToList()
            })
           .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);
    }
}
