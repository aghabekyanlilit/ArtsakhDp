using ArtsakhApp.Application.PersonFiles.Models.Commands;

namespace ArtsakhApp.Application.PersonFiles;
public interface IPersonFileService
{
    Task CreatePersonFilesAsync(CreatePersonFilesCommand request, CancellationToken cancellationToken);
    Task DeletePersonFilesAsync(DeletePersonFilesCommand request, CancellationToken cancellationToken);
}
