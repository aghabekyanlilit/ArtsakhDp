using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.MovableProperties.Models.Base;

namespace ArtsakhApp.Application.MovableProperties.Models;
public class UpdateMovablePropertyRequest : UpdateMovablePropertyRequestBase
{
    public string CoOwnerIds { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateMovablePropertyRequest : UpdateMovablePropertyRequestBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataRequest> TechnicalPassportFileRequests { get; set; }
    public List<CreateFileMetadataRequest> OwnershipDocumentFileRequests { get; set; }
}

