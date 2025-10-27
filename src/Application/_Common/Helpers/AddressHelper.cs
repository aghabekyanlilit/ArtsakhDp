using ArtsakhApp.Application.Addresses.Models.Responses;

namespace ArtsakhApp.Application._Common.Helpers;
public static class AddressHelper
{
    public static string FormatFullAddress(AddressResponse address)
    {
        if (address == null) return string.Empty;

        var parts = new[]
        {
            address.RepublicName,
            address.ProvinceName,
            address.CommunityName,
            address.StreetAndNumber
        };

        return string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }
}
