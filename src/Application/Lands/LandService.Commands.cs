using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
    public async Task<Guid> CreateAsync(CreateLandCommand request, CancellationToken cancellationToken)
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

            var addressId = await addressService.UpsertAddressAsync(request.Address, cancellationToken);

            var land = new Land
            {
                PersonId = ownerPersonId,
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
                    AssetId = land.Id,
                    AssetType = AssetType.Land,
                    CoOwnerIds = request.CoOwnerIds,
                    AssetOwnerPersonId = assetOwnerPersonId!.Value
                };

                await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
                entityId: land.Id,
                entityType: EntityType.Land,
                eventType: HistoryEventType.Created,
                targetDisplayName: land.Code,
                cancellationToken: cancellationToken
            );

            return land.Id;
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while creating land: {ex.Message}");
        }
    }

    public async Task UpdateAsync(UpdateLandCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await context.BeginTransactionAsync();

            var land = await context.Lands
                .Include(l => l.LegalPerson)
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(Land));

            await permissionCheckerService.EnsureCanEditAssetAsync(
                 land.PersonId,
                 land.LegalPerson?.PersonId,
                 land.VerificationStatus,
                 InformationType.Land,
                 cancellationToken);

            await UpdateLandDetailsAsync(request, land, cancellationToken);

            if (request.Address != null)
            {
                await addressService.UpsertAddressAsync(request.Address, cancellationToken);
            }

            if (request.CoOwnerIds != null)
            {
                var assetOwnerPersonId =
                    land.PersonId ?? land.LegalPerson?.PersonId;

                await assetCoOwnershipService.UpdateCoOwnersAsync(
                   land.Id,
                   request.CoOwnerIds,
                   AssetType.Land,
                   assetOwnerPersonId!.Value,
                   cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
               entityId: land.Id,
               entityType: EntityType.Land,
               eventType: HistoryEventType.Updated,
               targetDisplayName: land.Code,
               cancellationToken: cancellationToken
           );
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while updating land: {ex.Message}");
        }
    }

    private async Task UpdateLandDetailsAsync(UpdateLandCommand request, Land land, CancellationToken cancellationToken)
    {
        land.LandType = request.LandType;
        land.Area = request.Area;
        land.CertificateNumber = request.CertificateNumber;
        land.HasCertificateFiles = request.HasCertificateFiles;

        context.Lands.Update(land);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        await verificationManager.ChangeStatusAsync<Land>(
          request,
          InformationType.Land,
          VerificationEntityType.Land,
          cancellationToken);
    }
}
