using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.Lands.Models.Base;

namespace ArtsakhApp.Application.Lands.Models;
public class UpdateLandRequest : UpdateLandRequestBase
{
    public string CoOwnerIds { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateLandRequest : UpdateLandRequestBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataRequest> FileMetadataRequests { get; set; }
}
