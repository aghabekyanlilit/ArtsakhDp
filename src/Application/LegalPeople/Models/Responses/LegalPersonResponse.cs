using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Responses.Base;

namespace ArtsakhApp.Application.LegalPeople.Models.Responses;
public class LegalPersonResponse : LegalPersonBaseResponse
{
    // public List<FileMetadataResponse> RegistrationCertificatesFiles { get; set; }
    // public List<FileMetadataResponse> RegistryExtractsFiles { get; set; }
    public OwnerResponse Owner { get; set; }
    public List<OwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
