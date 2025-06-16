using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.Lands.Models.Commands.Base;

namespace ArtsakhApp.Application.Lands.Models.Commands;
public class UpdateLandCommand : UpdateLandCommandBase
{
    public string CoOwnerIds { get; set; }
    public string DeletedFileMetadataIds { get; set; }
}

public class ParsedUpdateLandRequest : UpdateLandCommandBase
{
    public List<Guid> CoOwnerIds { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataCommand> FileMetadataRequests { get; set; }
}
