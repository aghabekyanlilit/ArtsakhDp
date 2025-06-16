using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPersonFiles.Models.Commands;
public class CreateLegalPersonFilesCommand
{
    public Guid LegalPersonId { get; set; }
    public List<Guid> FileMetadataIds { get; set; }
    public LegalPersonFileType FileType { get; set; }
}

