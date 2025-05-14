using ArtsakhApp.Application.LegalPersonFiles.Models;

namespace ArtsakhApp.Application.LegalPersonFiles;
public interface ILegalPersonFileService
{
    Task CreateLegalPersonFilesAsync(CreateLegalPersonFilesRequest request, CancellationToken cancellationToken);
    Task DeleteLegalPersonFilesAsync(DeleteLegalPersonFilesRequest request, CancellationToken cancellationToken);
}

