using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application._Common.Helpers;
public static class AddressMappingHelper
{
    public static AddressResponse? MapAddressLocalized(Address? address, string? langCode)
    {
        if (address == null)
            return null;

        string GetLocalized<TContent>(
            IEnumerable<TContent>? contents,
            Func<TContent, string?> selector,
            Func<TContent, string> languageSelector)
        {
            if (contents == null || !contents.Any())
                return string.Empty;

            var exactMatch = contents.FirstOrDefault(t =>
                string.Equals(languageSelector(t), langCode, StringComparison.OrdinalIgnoreCase));

            if (exactMatch != null)
                return selector(exactMatch) ?? string.Empty;

            return selector(contents.First()) ?? string.Empty;
        }

        return new AddressResponse
        {
            RepublicName = GetLocalized(
                address.Republic?.RepublicContents,
                c => c.Name,
                c => c.Language.ToCode()
            ),
            ProvinceName = GetLocalized(
                address.Province?.ProvinceContents,
                c => c.Name,
                c => c.Language.ToCode()
            ),
            CommunityName = GetLocalized(
                address.Community?.CommunityContents,
                c => c.Name,
                c => c.Language.ToCode()
            ),
            StreetAndNumber = address.StreetAndNumber
        };
    }
}
