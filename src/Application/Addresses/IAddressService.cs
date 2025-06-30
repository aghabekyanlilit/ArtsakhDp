using ArtsakhApp.Application.Addresses.Models.Commands;

namespace ArtsakhApp.Application.Addresses;
public interface IAddressService
{
    Task<Guid> UpsertAddressAsync(
        UpsertAddressCommand request,
        CancellationToken cancellationToken);

    Task DeleteAddressAsync(
       Guid id,
       CancellationToken cancellationToken);
}
