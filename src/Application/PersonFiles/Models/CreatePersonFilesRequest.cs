using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonFiles.Models;
public class CreatePersonFilesRequest
{
    public Guid PersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
    public PersonFileType FileType { get; set; }
}
