using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;

namespace ArtsakhApp.Application.People.Models.Commands;
public class UpdatePersonCommand
{
    public Guid Id { get; set; }
    public PersonDetailsCommand PersonDetailsRequest { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataCommand> CreateFileMetadataRequests { get; set; }
}
