using ArtsakhApp.Application.PersonFiles.Models;

namespace ArtsakhApp.Application.PersonFiles;
public interface IPersonFileService
{
    Task CreatePersonFilesAsync(CreatePersonFilesRequest request, CancellationToken cancellationToken);
    Task DeletePersonFilesAsync(DeletePersonFilesRequest request, CancellationToken cancellationToken);
}
