using ArtsakhApp.Application.Buildings.Models.Commands.Base;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;

namespace ArtsakhApp.Application.Buildings.Models.Commands;
public class CreateBuildingCommand : CreateBuildingCommandBase
{
    public string CoOwnerIds { get; set; }
}

public class ParsedCreateBuildingRequest : CreateBuildingCommandBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<CreateFileMetadataCommand> FileMetadataRequests { get; set; }
}

