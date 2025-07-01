using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers;
public static class AddressMappingHelper
{
    public static AddressResponse? MapProjectedAddress(
        dynamic address,
        string langCode)
    {
        if (address == null)
            return null;

        string GetLocalized(
            IEnumerable<dynamic>? contents)
        {
            if (contents == null || !contents.Any())
                return string.Empty;

            var exact = contents.FirstOrDefault(c =>
                string.Equals(((Language)c.Language).ToCode(), langCode, StringComparison.OrdinalIgnoreCase));

            return (exact?.Name ?? contents.First().Name) ?? string.Empty;
        }

        return new AddressResponse
        {
            RepublicName = GetLocalized(address.Republic?.Contents),
            ProvinceName = GetLocalized(address.Province?.Contents),
            CommunityName = GetLocalized(address.Community?.Contents),
            StreetAndNumber = address.StreetAndNumber
        };
    }
}
