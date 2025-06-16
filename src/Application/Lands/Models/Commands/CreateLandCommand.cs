using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Commands.Base;

namespace ArtsakhApp.Application.Lands.Models.Commands;
public class CreateLandCommand : CreateLandCommandBase
{
    public string CoOwnerIds { get; set; }
}

public class ParsedCreateLandRequest : CreateLandCommandBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<CreateFileMetadataCommand> FileMetadataRequests { get; set; }
}

