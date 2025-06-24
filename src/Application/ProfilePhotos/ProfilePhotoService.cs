using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.PersonFiles;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ProfilePhotos;
public class ProfilePhotoService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService,
    IPersonFileService personFileService,
    ICurrentUserService currentUserService) : IProfilePhotoService
{
    public async Task<FileMetadataResponse?> GetProfilePhotoAsync(CancellationToken cancellationToken)
    {
        var personFile = await context.PersonFiles
            .Include(pf => pf.FileMetadata)
            .Where(pf => pf.PersonId == currentUserService.PersonId && pf.FileType == PersonFileType.ProfilePhoto)
            .OrderByDescending(pf => pf.Created)
            .FirstOrDefaultAsync(cancellationToken);

        if (personFile?.FileMetadata == null)
            return null;

        var file = personFile.FileMetadata;

        return new FileMetadataResponse
        {
            Id = file.Id,
            Filename = file.Filename,
            Path = file.Path,
            FileSize = file.FileSize,
            Extenstion = file.Extenstion,
        };
    }

    public async Task<FileMetadataResponse> UploadProfilePhotoAsync(CreateFileMetadataCommand request, CancellationToken cancellationToken)
    {
        if (currentUserService.PersonId == null)
            throw new InvalidOperationException("PersonId is missing.");

        var personId = currentUserService.PersonId.Value;

        var fileId = await fileMetadataService.CreateFileMetadataEntryAsync(request, cancellationToken);

        await personFileService.CreatePersonFileAsync(personId, fileId, PersonFileType.ProfilePhoto, cancellationToken);

        var file = await context.FileMetadataEntries.FindAsync(fileId, cancellationToken) 
            ?? throw new InvalidOperationException("File metadata entry not found.");

        return new FileMetadataResponse
        {
            Id = fileId,
            Filename = request.Filename,
            Path = file.Path,
            FileSize = file.FileSize,
            Extenstion = file.Extenstion,
        };
    }

    public async Task<FileMetadataResponse> ChangeProfilePhotoAsync(CreateFileMetadataCommand request, CancellationToken cancellationToken)
    {
        if (currentUserService.PersonId == null)
            throw new InvalidOperationException("PersonId is missing.");

        var personId = currentUserService.PersonId.Value;

        var existing = await context.PersonFiles
            .Where(pf => pf.PersonId == personId && pf.FileType == PersonFileType.ProfilePhoto)
            .ToListAsync(cancellationToken);

        foreach (var file in existing)
        {
            await personFileService.DeletePersonFileAsync(personId, file.FileMetadataId, cancellationToken);
        }

        var fileId = await fileMetadataService.CreateFileMetadataEntryAsync(request, cancellationToken);
        await personFileService.CreatePersonFileAsync(personId, fileId, PersonFileType.ProfilePhoto, cancellationToken);

        var fileEntity = await context.FileMetadataEntries.FindAsync(fileId, cancellationToken)
            ?? throw new InvalidOperationException("File metadata entry not found.");

        return new FileMetadataResponse
        {
            Id = fileEntity.Id,
            Filename = fileEntity.Filename,
            Path = fileEntity.Path,
            FileSize = fileEntity.FileSize,
            Extenstion = fileEntity.Extenstion,
        };
    }

    public async Task DeleteProfilePhotoAsync(CancellationToken cancellationToken)
    {
        if (currentUserService.PersonId == null)
        {
            throw new InvalidOperationException("PersonId is missing.");
        }

        var files = await context.PersonFiles
                .Where(pf => pf.PersonId == currentUserService.PersonId && pf.FileType == PersonFileType.ProfilePhoto)
                .ToListAsync(cancellationToken);

        foreach (var file in files)
        {
            await personFileService.DeletePersonFileAsync((Guid)currentUserService.PersonId, file.FileMetadataId, cancellationToken);
        }
    }
}
