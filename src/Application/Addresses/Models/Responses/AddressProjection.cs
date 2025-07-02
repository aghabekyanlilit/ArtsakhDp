using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Addresses.Models.Responses;
public class AddressProjection
{
    public Guid Id { get; set; }
    public string? StreetAndNumber { get; set; }
    public AddressPart? Republic { get; set; }
    public AddressPart? Province { get; set; }
    public AddressPart? Community { get; set; }
}

public class AddressPart
{
    public Guid Id { get; set; }
    public IEnumerable<AddressContent> Contents { get; set; } = Enumerable.Empty<AddressContent>();
}

public class AddressContent
{
    public string Name { get; set; } = null!;
    public Language Language { get; set; }
}
