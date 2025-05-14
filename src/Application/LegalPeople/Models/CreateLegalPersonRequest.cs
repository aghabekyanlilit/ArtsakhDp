using ArtsakhApp.Application.AssetCoOwnerships.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.LegalPeople.Models.Base;

namespace ArtsakhApp.Application.LegalPeople.Models;
public class CreateLegalPersonRequest : CreateLegalPersonRequestBase
{
    public string CoOwnersJson { get; set; }
}

public class ParsedCreateLegalPersonRequest : CreateLegalPersonRequestBase
{
    public List<CoOwnerWithPercentage> CoOwners { get; set; }
    public List<CreateFileMetadataRequest> RegistrationCertificatesFileRequests { get; set; }
    public List<CreateFileMetadataRequest> RegistryExtractsFileRequests { get; set; }
}

