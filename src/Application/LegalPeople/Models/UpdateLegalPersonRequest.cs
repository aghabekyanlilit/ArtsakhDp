using ArtsakhApp.Application.AssetCoOwnerships.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.LegalPeople.Models.Base;

namespace ArtsakhApp.Application.LegalPeople.Models;
public class UpdateLegalPersonRequest : UpdateLegalPersonRequestBase
{
    public string CoOwnersJson { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateLegalPersonRequest : UpdateLegalPersonRequestBase
{
    public List<CoOwnerWithPercentage> CoOwners { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataRequest> RegistrationCertificatesFileRequests { get; set; }
    public List<CreateFileMetadataRequest> RegistryExtractsFileRequests { get; set; }
}

