using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPersonFiles.Models;
public class CreateLegalPersonFilesRequest
{
    public Guid LegalPersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
    public LegalPersonFileType FileType { get; set; }
}

