using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Addresses;
public class AddressService(IApplicationDbContext context) : IAddressService
{
    public async Task<(Guid Id, AddressBrief? Brief)> CreateAddressAsync(
        CreateAddressRequest request,
        bool withBrief,
        CancellationToken cancellationToken)
    {
        var address = new Address
        {
            RepublicId = request.RepublicId,
            ProvinceId = request.ProvinceId,
            CommunityId = request.CommunityId,
            StreetAndNumber = request.StreetAndNumber,
        };

        await context.Addresses.AddAsync(address, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        AddressBrief? brief = null;
        if (withBrief)
        {
            brief = await CreateBriefAsync(request.RepublicId, request.ProvinceId, request.CommunityId, request.StreetAndNumber, cancellationToken);
        }

        return (address.Id, brief);
    }

    public async Task<(Guid Id, AddressBrief? Brief)> UpdateAddressAsync(
        UpdateAddressRequest request,
        bool withBrief,
        CancellationToken cancellationToken)
    {
        var address = await context.Addresses
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new InvalidOperationException("Address not found.");

        address.RepublicId = request.RepublicId;
        address.ProvinceId = request.ProvinceId;
        address.CommunityId = request.CommunityId;
        address.StreetAndNumber = request.StreetAndNumber;

        await context.SaveChangesAsync(cancellationToken);

        AddressBrief? brief = null;
        if (withBrief)
        {
            brief = await CreateBriefAsync(request.RepublicId, request.ProvinceId, request.CommunityId, request.StreetAndNumber, cancellationToken);
        }

        return (address.Id, brief);
    }

    private async Task<AddressBrief> CreateBriefAsync(
        Guid republicId,
        Guid? provinceId,
        Guid? communityId,
        string street,
        CancellationToken cancellationToken)
    {
        var brief = new AddressBrief { StreetAndNumber = street };

        if (communityId.HasValue)
        {
            var community = await context.Communities
                .Where(x => x.Id == communityId.Value)
                .Select(x => new
                {
                    CommunityName = x.Name,
                    ProvinceName = x.Province.Name,
                    RepublicName = x.Province.Republic.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (community == null)
                throw new InvalidOperationException("Community not found.");

            brief.Community = community.CommunityName;
            brief.Province = community.ProvinceName;
            brief.Republic = community.RepublicName;
        }
        else if (provinceId.HasValue)
        {
            var province = await context.Provinces
                .Where(x => x.Id == provinceId.Value)
                .Select(x => new
                {
                    ProvinceName = x.Name,
                    RepublicName = x.Republic.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (province == null)
                throw new InvalidOperationException("Province not found.");

            brief.Province = province.ProvinceName;
            brief.Republic = province.RepublicName;
        }
        else
        {
            var republic = await context.Republics
                .Where(x => x.Id == republicId)
                .Select(x => new
                {
                    RepublicName = x.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (republic == null)
                throw new InvalidOperationException("Republic not found.");

            brief.Republic = republic.RepublicName;
        }

        return brief;
    }
}

