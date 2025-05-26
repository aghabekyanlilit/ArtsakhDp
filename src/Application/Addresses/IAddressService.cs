using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.Addresses;
public interface IAddressService
{
    Task<(Guid Id, AddressBrief? Brief)> UpsertAddressAsync(
        UpsertAddressRequest request,
        bool withBrief,
        CancellationToken cancellationToken);

    Task DeleteAddressAsync(
       Guid id,
       CancellationToken cancellationToken);
}
