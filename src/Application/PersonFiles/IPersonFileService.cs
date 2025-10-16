using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonFiles;
public interface IPersonFileService
{
    Task CreatePersonFileAsync(Guid personId, Guid fileMetadataId, PersonFileType fileType, CancellationToken cancellationToken);
    Task CreatePersonFilesAsync(CreatePersonFilesCommand request, CancellationToken cancellationToken);
    Task DeletePersonFileAsync(DeletePersonFileCommand request, CancellationToken cancellationToken);
    Task DeletePersonFilesAsync(DeletePersonFilesCommand request, CancellationToken cancellationToken);
    Task<List<PersonFile>> GetPersonFilesAsync(
        Guid personId,
        CancellationToken cancellationToken);
}
