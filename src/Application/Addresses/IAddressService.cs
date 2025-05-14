using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.Addresses;
public interface IAddressService
{
    Task<(Guid Id, AddressBrief? Brief)> CreateAddressAsync(
        CreateAddressRequest request,
        bool withBrief,
        CancellationToken cancellationToken);

    Task<(Guid Id, AddressBrief? Brief)> UpdateAddressAsync(
        UpdateAddressRequest request,
        bool withBrief,
        CancellationToken cancellationToken);
}
