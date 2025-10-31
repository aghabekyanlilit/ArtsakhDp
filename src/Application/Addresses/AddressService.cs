using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Addresses.Models.Commands;

namespace ArtsakhApp.Application.Addresses;
public class AddressService(IApplicationDbContext context) : IAddressService
{
    public async Task<Guid> UpsertAddressAsync(
       UpsertAddressCommand request,
       CancellationToken cancellationToken)
    {
        var isNew = !request.Id.HasValue;

        var address = isNew
            ? new Address()
            : await context.Addresses
                .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
                ?? throw new InvalidOperationException("Address not found.");

        if (request.RepublicId is null)
            throw new ArgumentNullException(nameof(request.RepublicId), "RepublicId is required.");

        address.RepublicId = request.RepublicId.Value;
        address.ProvinceId = request.ProvinceId;
        address.CommunityId = request.CommunityId;
        address.StreetAndNumber = request.StreetAndNumber ?? string.Empty;

        if (isNew)
            await context.Addresses.AddAsync(address, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return address.Id;
    }

    public async Task DeleteAddressAsync(Guid id, CancellationToken cancellationToken)
    {
        var address = await context.Addresses
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Address not found.");

        context.Addresses.Remove(address);
        await context.SaveChangesAsync(cancellationToken);
    }
}

