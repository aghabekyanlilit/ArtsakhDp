using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Commands.Base;

namespace ArtsakhApp.Application.LegalPeople.Models.Commands;
public class CreateLegalPersonCommand : CreateLegalPersonCommandBase
{
    public string CoOwnersJson { get; set; }
}

public class ParsedCreateLegalPersonRequest : CreateLegalPersonCommandBase
{
    public List<CoOwnerWithPercentage> CoOwners { get; set; }
    public List<CreateFileMetadataCommand> RegistrationCertificatesFileRequests { get; set; }
    public List<CreateFileMetadataCommand> RegistryExtractsFileRequests { get; set; }
}

