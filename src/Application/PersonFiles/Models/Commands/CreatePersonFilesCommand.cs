using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonFiles.Models.Commands;
public class CreatePersonFilesCommand
{
    public Guid PersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
    public PersonFileType FileType { get; set; }
}
