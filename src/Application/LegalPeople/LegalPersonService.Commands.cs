using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public partial class LegalPersonService
{
    public async Task<Guid> CreateAsync(CreateLegalPersonCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await context.BeginTransactionAsync();

            var personIdToCheck = currentUserService.IsCustomer() ? CurrentPersonId : request.OwnerPersonId;

            if (!personIdToCheck.HasValue)
                throw new InvalidOperationException("Owner person ID must be specified.");

            var personExists = await context.People
                .AsNoTracking()
                .AnyAsync(x => x.Id == personIdToCheck &&
                               (currentUserService.IsCustomer() ? x.VerificationStatus == VerificationStatus.Approved : true),
                          cancellationToken);

            if (!personExists)
                throw new RestApiResponseException("Person is not approved.");

            var addressId = await addressService.UpsertAddressAsync(request.Address, cancellationToken);
            var registrationDate = DateTime.TryParse(request.RegistrationDate, out var dt) ? dt : (DateTime?)null;

            var legalPerson = new LegalPerson
            {
                PersonId = personIdToCheck.Value,
                Name = request.Name,
                TaxNumber = request.TaxNumber,
                OrganizationType = request.OrganizationType,
                RegistrationNumber = request.RegistrationNumber,
                RegistrationDate = registrationDate,
                AddressId = addressId,
                OwnershipPercentage = request.OwnershipPercentage,
                LastYearTurnover = request.LastYearTurnover,
                AssetsValue = request.AssetsValue,
                BusinessEstimatedValue = request.BusinessEstimatedValue,
                HasCertificateFiles = request.HasCertificateFiles,
                HasRegistryExtractFiles = request.HasRegistryExtractFiles,
                VerificationStatus = VerificationStatus.Pending,
                Code = await codeGenerator.GenerateNextCodeAsync<LegalPerson>()
            };

            await context.LegalPeople.AddAsync(legalPerson, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            if (request.CoOwners?.Count > 0)
            {
                var createAssetCoOwnershipRequest = new UpsertAssetCoOwnershipWithPercentageCommand
                {
                    AssetId = legalPerson.Id,
                    AssetType = AssetType.LegalPerson,
                    CoOwners = request.CoOwners,
                    AssetOwnerPersonId = legalPerson.PersonId
                };

                await assetCoOwnershipService.CreateAssetCoOwnershipsWithPercentagesAsync(
                    createAssetCoOwnershipRequest, 
                    cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
               entityId: legalPerson.Id,
               entityType: EntityType.LegalPerson,
               eventType: HistoryEventType.Created,
               targetDisplayName: legalPerson.Code,
               cancellationToken: cancellationToken
            );

            return legalPerson.Id;
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while creating legal person: {ex.Message}");
        }
    }

    public async Task UpdateAsync(UpdateLegalPersonCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await context.BeginTransactionAsync();

            var legalPerson = await context.LegalPeople
                .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(LegalPerson));

            await permissionCheckerService.EnsureCanEditAssetAsync(
               legalPerson.PersonId,
               null,
               legalPerson.VerificationStatus,
               InformationType.LegalPerson,
               cancellationToken);

            await UpdateLegalPersonDetailsAsync(request, legalPerson, cancellationToken);

            if (request.Address != null)
            {
                await addressService.UpsertAddressAsync(request.Address, cancellationToken);
            }

            if (request.CoOwners != null)
            {
                var updateAssetCoOwnershipRequest = new UpsertAssetCoOwnershipWithPercentageCommand
                {
                    AssetId = legalPerson.Id,
                    AssetType = AssetType.LegalPerson,
                    CoOwners = request.CoOwners,
                    AssetOwnerPersonId = legalPerson.PersonId
                };
                await assetCoOwnershipService.UpdateAssetCoOwnershipsWithPercentagesAsync(updateAssetCoOwnershipRequest, cancellationToken);
            }

            await context.CommitTransactionAsync();

            await actionHistoryService.CreateAsync(
               entityId: legalPerson.Id,
               entityType: EntityType.LegalPerson,
               eventType: HistoryEventType.Updated,
               targetDisplayName: legalPerson.Code,
               cancellationToken: cancellationToken
            );
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException($"Error while updating legal person: {ex.Message}");
        }
    }

    private async Task UpdateLegalPersonDetailsAsync(UpdateLegalPersonCommand request, LegalPerson legalPerson, CancellationToken cancellationToken)
    {
        var registrationDate = DateTime.TryParse(request.RegistrationDate, out var dt) ? dt : (DateTime?)null;

        legalPerson.Name = request.Name;
        legalPerson.TaxNumber = request.TaxNumber;
        legalPerson.OrganizationType = request.OrganizationType;
        legalPerson.RegistrationNumber = request.RegistrationNumber;
        legalPerson.RegistrationDate = registrationDate;
        legalPerson.OwnershipPercentage = request.OwnershipPercentage;
        legalPerson.LastYearTurnover = request.LastYearTurnover;
        legalPerson.AssetsValue = request.AssetsValue;
        legalPerson.BusinessEstimatedValue = request.BusinessEstimatedValue;
        legalPerson.HasCertificateFiles = request.HasCertificateFiles;
        legalPerson.HasRegistryExtractFiles = request.HasRegistryExtractFiles;

        context.LegalPeople.Update(legalPerson);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        await verificationManager.ChangeStatusAsync<LegalPerson>(
        request,
        InformationType.LegalPerson,
        VerificationEntityType.LegalPerson,
        cancellationToken);
    }
}
