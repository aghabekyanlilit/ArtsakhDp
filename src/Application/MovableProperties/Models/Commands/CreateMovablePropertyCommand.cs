using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Commands.Base;

namespace ArtsakhApp.Application.MovableProperties.Models.Commands;
public class CreateMovablePropertyCommand : CreateMovablePropertyCommandBase
{
    public string CoOwnerIds { get; set; }
}

public class ParsedCreateMovablePropertyRequest : CreateMovablePropertyCommandBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<CreateFileMetadataCommand> TechnicalPassportFileRequests { get; set; }
    public List<CreateFileMetadataCommand> OwnershipDocumentFileRequests { get; set; }
}
