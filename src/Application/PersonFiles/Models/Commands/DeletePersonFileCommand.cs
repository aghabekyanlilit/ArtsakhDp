namespace ArtsakhApp.Application.PersonFiles.Models.Commands;
public class DeletePersonFileCommand
{
    public Guid? PersonId { get; set; }
    public Guid FileMetadataId { get; set; }
}
