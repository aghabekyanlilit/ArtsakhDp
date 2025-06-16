using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Commands.Base;

namespace ArtsakhApp.Application.MovableProperties.Models.Commands;
public class UpdateMovablePropertyCommand : UpdateMovablePropertyCommandBase
{
    public string CoOwnerIds { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateMovablePropertyRequest : UpdateMovablePropertyCommandBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataCommand> TechnicalPassportFileRequests { get; set; }
    public List<CreateFileMetadataCommand> OwnershipDocumentFileRequests { get; set; }
}

