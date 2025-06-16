using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Commands.Base;

namespace ArtsakhApp.Application.LegalPeople.Models.Commands;
public class UpdateLegalPersonCommand : UpdateLegalPersonCommandBase
{
    public string CoOwnersJson { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateLegalPersonRequest : UpdateLegalPersonCommandBase
{
    public List<CoOwnerWithPercentage> CoOwners { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataCommand> RegistrationCertificatesFileRequests { get; set; }
    public List<CreateFileMetadataCommand> RegistryExtractsFileRequests { get; set; }
}

