using ArtsakhApp.Application.Buildings.Models.Base;
using ArtsakhApp.Application.FileMetadataEntries.Models;

namespace ArtsakhApp.Application.Buildings.Models;
public class UpdateBuildingRequest : UpdateBuildingRequestBase
{
    public string CoOwnerIds { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateBuildingRequest : UpdateBuildingRequestBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataRequest> FileMetadataRequests { get; set; }
}
