using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.Buildings.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    public async Task<Guid> CreateBuildingAsync(CreateBuildingCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await context.BeginTransactionAsync();

            await permissionCheckerService.EnsureCanAddAssetAsync(request.OwnerPersonId, request.LegalPersonId, cancellationToken);

            Guid? ownerPersonId = null;

            if (request.LegalPersonId is null)
            {
                if (currentUserService.IsCustomer())
                {
                    if (request.OwnerPersonId is not null)
                        throw new RestApiResponseException("Customers cannot specify OwnerPersonId.");

                    ownerPersonId = CurrentPersonId; 
                }
                else
                {
                    ownerPersonId = request.OwnerPersonId;
                }
            }

            var addressId = await addressService.UpsertAddressAsync(request.RegistrationAddress, cancellationToken);

            var building = new Building
            {
                PersonId = ownerPersonId,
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
                Guid? assetOwnerPersonId = ownerPersonId;

                if (request.LegalPersonId.HasValue)
                {
                    assetOwnerPersonId = await context.LegalPeople
                        .Where(x => x.Id == request.LegalPersonId)
                        .Select(x => x.PersonId)
                        .FirstAsync(cancellationToken);
                }

                var createAssetCoOwnershipRequest = new CreateAssetCoOwnershipCommand
                {
                    AssetId = building.Id,
                    AssetType = AssetType.Building,
                    CoOwnerIds = request.CoOwnerIds,
                    AssetOwnerPersonId = assetOwnerPersonId!.Value
                };

                await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
                entityId: building.Id,
                entityType: EntityType.Building,
                eventType: HistoryEventType.Created,
                targetDisplayName: building.Code,
                cancellationToken: cancellationToken
            );

            return building.Id;
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    public async Task UpdateBuildingAsync(UpdateBuildingCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await context.BeginTransactionAsync();

            var building = await context.Buildings
                .Include(b => b.LegalPerson)
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(Building), request.Id);

            await permissionCheckerService.EnsureCanEditAssetAsync(
               building.PersonId,
               building.LegalPerson?.PersonId,
               building.VerificationStatus,
               InformationType.Building,
               cancellationToken);

            await UpdateBuildingDetailsAsync(request, building, cancellationToken);

            if (request.RegistrationAddress != null)
            {
                await addressService.UpsertAddressAsync(request.RegistrationAddress, cancellationToken);
            }

            if (request.CoOwnerIds != null)
            {
                var assetOwnerPersonId =
                    building.PersonId ?? building.LegalPerson?.PersonId;

                await assetCoOwnershipService.UpdateCoOwnersAsync(
                    building.Id,
                    request.CoOwnerIds,
                    AssetType.Building,
                    assetOwnerPersonId!.Value,
                    cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
              entityId: building.Id,
              entityType: EntityType.Building,
              eventType: HistoryEventType.Updated,
              targetDisplayName: building.Code,
              cancellationToken: cancellationToken
            );
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while updating building: {ex.Message}");
        }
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

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        await verificationManager.ChangeStatusAsync<Building>(
          request,
          InformationType.Building,
          VerificationEntityType.Building,
          cancellationToken);
    }
}
