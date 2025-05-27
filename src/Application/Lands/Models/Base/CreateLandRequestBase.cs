using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Base;
public abstract class CreateLandRequestBase
{
    public LandType LandType { get; set; }
    public UpsertAddressRequest Address { get; set; }
    public decimal Area { get; set; }
}

