using ArtsakhApp.Application.Addresses.Models.Commands;

namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class PersonAddressInfo
{
    public bool AddressMatches { get; set; }
    public UpsertAddressCommand? RegistrationAddress { get; set; }
    public UpsertAddressCommand? ResidentialAddress { get; set; }
    public UpsertAddressCommand? Birthplace { get; set; }
}
