using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.Addresses;
public interface IAddressService
{
    Task<Tuple<Guid, AddressBrief>> CreateAddressAsync(CreateAddressRequest request, CancellationToken cancellationToken);
    Task<AddressBrief> UpdateAddressAsync(UpdateAddressRequest request, CancellationToken cancellationToken);
}
