using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Addresses.Models.Commands;

namespace ArtsakhApp.Application.Addresses;
public class AddressService(IApplicationDbContext context) : IAddressService
{
    public async Task<(Guid Id, AddressBrief? Brief)> UpsertAddressAsync(
       UpsertAddressCommand request,
       bool withBrief,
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

        var brief = withBrief
            ? await CreateBriefAsync(request, cancellationToken)
            : null;

        return (address.Id, brief);
    }

    public async Task DeleteAddressAsync(Guid id, CancellationToken cancellationToken)
    {
        var address = await context.Addresses
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Address not found.");

        context.Addresses.Remove(address);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<AddressBrief> CreateBriefAsync(
        UpsertAddressCommand request,
        CancellationToken cancellationToken)
    {
        var language = request.Language;
        var brief = new AddressBrief { StreetAndNumber = request.StreetAndNumber };

        if (request.CommunityId is Guid communityId)
        {
            var data = await context.Communities
                .Where(x => x.Id == communityId)
                .Select(x => new
                {
                    CommunityName = x.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    ProvinceName = x.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    RepublicName = x.Province.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (data == null)
                throw new InvalidOperationException("Community not found.");

            brief.Community = data.CommunityName;
            brief.Province = data.ProvinceName;
            brief.Republic = data.RepublicName ?? string.Empty;
            return brief;
        }

        if (request.ProvinceId is Guid provinceId)
        {
            var data = await context.Provinces
                .Where(x => x.Id == provinceId)
                .Select(x => new
                {
                    ProvinceName = x.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    RepublicName = x.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (data == null)
                throw new InvalidOperationException("Province not found.");

            brief.Province = data.ProvinceName;
            brief.Republic = data.RepublicName ?? string.Empty;
            return brief;
        }

        var republicName = await context.Republics
            .Where(x => x.Id == request.RepublicId)
            .Select(x => x.RepublicContents
                .Where(r => r.Language == language)
                .Select(r => r.Name)
                .FirstOrDefault())
            .FirstOrDefaultAsync(cancellationToken);

        if (republicName == null)
            throw new InvalidOperationException("Republic not found.");

        brief.Republic = republicName;
        return brief;
    }
}

