using ArtsakhApp.Application.FileMetadataEntries.Models;

namespace ArtsakhApp.Application.People.Models;
public class UpdatePersonRequest
{
    public Guid Id { get; set; }
    public FullPersonRequest FullPersonRequest { get; set; }
    public List<Guid> DeletedFileMetadataIds { get; set; }
    public List<CreateFileMetadataRequest> CreateFileMetadataRequests { get; set; }
}
