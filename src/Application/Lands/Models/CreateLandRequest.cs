using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.Lands.Models.Base;

namespace ArtsakhApp.Application.Lands.Models;
public class CreateLandRequest : CreateLandRequestBase
{
    public string CoOwnerIds { get; set; }
}

public class ParsedCreateLandRequest : CreateLandRequestBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<CreateFileMetadataRequest> FileMetadataRequests { get; set; }
}

