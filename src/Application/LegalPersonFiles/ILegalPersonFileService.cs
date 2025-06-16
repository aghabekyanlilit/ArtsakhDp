using ArtsakhApp.Application.LegalPersonFiles.Models.Commands;

namespace ArtsakhApp.Application.LegalPersonFiles;
public interface ILegalPersonFileService
{
    Task CreateLegalPersonFilesAsync(CreateLegalPersonFilesCommand request, CancellationToken cancellationToken);
    Task DeleteLegalPersonFilesAsync(DeleteLegalPersonFilesCommand request, CancellationToken cancellationToken);
}

