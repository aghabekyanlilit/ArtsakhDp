using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Base;
public class UpdateLegalPersonRequestBase
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string TaxNumber { get; set; }
    public OrganizationType OrganizationType { get; set; }
    public string RegistrationNumber { get; set; }
    public DateTime RegistrationDate { get; set; }
    public UpdateAddressRequest Address { get; set; }
    public decimal OwnershipPercentage { get; set; }
    public decimal? LastYearTurnover { get; set; }
    public decimal? AssetsValue { get; set; }
    public decimal? BusinessEstimatedValue { get; set; }
}
