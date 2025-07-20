using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Commands.Base;
public abstract class CreateLandCommandBase
{
    public LandType LandType { get; set; }
    public UpsertAddressCommand Address { get; set; }
    public decimal Area { get; set; }
    public string CertificateNumber { get; set; }
}

