using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.MovableProperties.Models.Base;

namespace ArtsakhApp.Application.MovableProperties.Models;
public class CreateMovablePropertyRequest : CreateMovablePropertyRequestBase
{
    public string CoOwnerIds { get; set; }
}

public class ParsedCreateMovablePropertyRequest : CreateMovablePropertyRequestBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<CreateFileMetadataRequest> TechnicalPassportFileRequests { get; set; }
    public List<CreateFileMetadataRequest> OwnershipDocumentFileRequests { get; set; }
}
