using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.Addresses.Models;

namespace ArtsakhApp.Application.Addresses;
public class AddressService(
    IApplicationDbContext context) : IAddressService
{
    public async Task<Tuple<Guid, AddressBrief>> CreateAddressAsync(CreateAddressRequest request, CancellationToken cancellationToken)
    {
        var addressRead = await context.Communities
                                        .Where(x => x.Id == request.CommunityId)
                                        .Include(x => x.Province)
                                            .ThenInclude(p => p!.Republic)
                                        .Select(x => new AddressBrief
                                        {
                                            Republic = x.Province.Republic.Name,
                                            Province = x.Province.Name,
                                            Community = x.Name,
                                            StreetAndNumber = request.StreetAndNumber
                                        }).FirstOrDefaultAsync(cancellationToken) ?? throw new InvalidOperationException("Community not found.");
        var address = new Address
        {
            RepublicId = request.RepublicId,
            ProvinceId = request.ProvinceId,
            CommunityId = request.CommunityId,
            StreetAndNumber = request.StreetAndNumber,
        };

        await context.Addresses.AddAsync(address, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new Tuple<Guid, AddressBrief>(address.Id, addressRead);
    }

    public async Task<AddressBrief> UpdateAddressAsync(UpdateAddressRequest request, CancellationToken cancellationToken)
    {
        var address = await context.Addresses
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken) 
            ?? throw new InvalidOperationException("Address not found.");

        address.RepublicId = request.RepublicId;
        address.ProvinceId = request.ProvinceId;
        address.CommunityId = request.CommunityId;
        address.StreetAndNumber = request.StreetAndNumber;

        await context.SaveChangesAsync(cancellationToken);

        var addressBrief = await context.Communities
            .Where(x => x.Id == request.CommunityId)
            .Include(x => x.Province)
                .ThenInclude(p => p!.Republic)
            .Select(x => new AddressBrief
            {
                Republic = x.Province.Republic.Name,
                Province = x.Province.Name,
                Community = x.Name,
                StreetAndNumber = request.StreetAndNumber
            }).FirstOrDefaultAsync(cancellationToken) ?? throw new InvalidOperationException("Community not found.");

        return addressBrief;
    }
}
