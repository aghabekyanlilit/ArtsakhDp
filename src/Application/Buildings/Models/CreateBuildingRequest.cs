using ArtsakhApp.Application.Buildings.Models.Base;
using ArtsakhApp.Application.FileMetadataEntries.Models;

namespace ArtsakhApp.Application.Buildings.Models;
public class CreateBuildingRequest : CreateBuildingRequestBase
{
    public string CoOwnerIds { get; set; }
}

public class ParsedCreateBuildingRequest : CreateBuildingRequestBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<CreateFileMetadataRequest> FileMetadataRequests { get; set; }
}

