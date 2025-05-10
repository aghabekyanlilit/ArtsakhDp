using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models;
public class ParsedUpdateBuildingRequest
{
    public Guid Id { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public UpdateAddressRequest RegistrationAddress { get; set; }
    public string CertificateNumber { get; set; }
    public string CertificateDetails { get; set; }

    public List<Guid> CoOwnerIds { get; set; }
    public List<Guid> DeletedFileBaseIds { get; set; }
    public List<CreateFileMetadataRequest> FileBaseRequests { get; set; }
}

