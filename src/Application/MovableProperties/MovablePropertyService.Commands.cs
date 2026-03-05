using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
    public async Task<Guid> CreateAsync(CreateMovablePropertyCommand request, CancellationToken cancellationToken)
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

            var releaseDate = DateTime.TryParse(request.ReleaseDate, out var dt) ? dt : (DateTime?)null;

            var movableProperty = new MovableProperty
            {
                PersonId = ownerPersonId,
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
                    AssetId = movableProperty.Id,
                    AssetType = AssetType.MovableProperty,
                    CoOwnerIds = request.CoOwnerIds,
                    AssetOwnerPersonId = assetOwnerPersonId!.Value
                };

                await assetCoOwnershipService.CreateAssetCoOwnershipsAsync(createAssetCoOwnershipRequest, cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
               entityId: movableProperty.Id,
               entityType: EntityType.MovableProperty,
               eventType: HistoryEventType.Created,
               targetDisplayName: movableProperty.Code,
               cancellationToken: cancellationToken
            );

            return movableProperty.Id;
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while creating movable property: {ex.Message}");
        }
    }

    public async Task UpdateAsync(UpdateMovablePropertyCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await context.BeginTransactionAsync();

            var movableProperty = await context.MovableProperties
                .Include(mp => mp.LegalPerson)
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(MovableProperty));

            await permissionCheckerService.EnsureCanEditAssetAsync(
                  movableProperty.PersonId,
                  movableProperty.LegalPerson?.PersonId,
                  movableProperty.VerificationStatus,
                  InformationType.MovableProperty,
                  cancellationToken);

            await UpdateMovablePropertyDetailsAsync(request, movableProperty, cancellationToken);

            if (request.CoOwnerIds != null)
            {
                var assetOwnerPersonId =
                    movableProperty.PersonId ?? movableProperty.LegalPerson?.PersonId;

                await assetCoOwnershipService.UpdateCoOwnersAsync(
                    movableProperty.Id,
                    request.CoOwnerIds,
                    AssetType.MovableProperty,
                    assetOwnerPersonId!.Value,
                    cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
               entityId: movableProperty.Id,
               entityType: EntityType.MovableProperty,
               eventType: HistoryEventType.Updated,
               targetDisplayName: movableProperty.Code,
               cancellationToken: cancellationToken
            );
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while updating movable property: {ex.Message}");
        }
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

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        await verificationManager.ChangeStatusAsync<MovableProperty>(
           request,
           InformationType.MovableProperty,
           VerificationEntityType.MovableProperty,
           cancellationToken);
    }
}
