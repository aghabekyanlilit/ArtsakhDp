using ArtsakhApp.Application.Buildings.Models.Commands.Base;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;

namespace ArtsakhApp.Application.Buildings.Models.Commands;
public class UpdateBuildingCommand : UpdateBuildingCommandBase
{
    public string CoOwnerIds { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateBuildingRequest : UpdateBuildingCommandBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataCommand> FileMetadataRequests { get; set; }
}
