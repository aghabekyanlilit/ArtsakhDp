using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.FileStorages.Models.Commands;
using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.FileMetadataEntries;
public class FileMetadataService(
    IApplicationDbContext context,
    IFileStorageService fileStorageService) : IFileMetadataService
{
    public List<CreateFileMetadataCommand> PrepareFileMetadataEntriesRequests(List<IFormFile> files)
    {
        var fileBaseRequests = new List<CreateFileMetadataCommand>();

        foreach (var file in files)
        {
            var request = new CreateFileMetadataCommand
            {
                Stream = file.OpenReadStream(),
                Filename = file.FileName,
                ContentType = file.ContentType,
                Extenstion = Path.GetExtension(file.FileName),
                FileSize = file.Length
            };

            fileBaseRequests.Add(request);
        }

        return fileBaseRequests;
    }

    public async Task<Guid> CreateFileMetadataEntryAsync(CreateFileMetadataCommand request, CancellationToken cancellationToken)
    {
        var path = await fileStorageService.Upload(new UploadFileCommand
        {
            Stream = request.Stream,
            Filename = request.Filename
        });

        var fileMetadata = new FileMetadata
        {
            Filename = request.Filename,
            Path = path,
            ContentType = request.ContentType,
            Extenstion = request.Extenstion,
            FileSize = request.FileSize,
        };

        context.FileMetadataEntries.Add(fileMetadata);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return fileMetadata.Id;
        }
        catch
        {
            await fileStorageService.DeleteFileAsync(fileMetadata.Path);
            throw new RestApiResponseException(ErrorMessage.CreateFailed);
        }
    }


    public async Task<List<Guid>> CreateFileMetadataEntriesAsync(List<CreateFileMetadataCommand> requests, CancellationToken cancellationToken)
    {
        var fileBaseIds = new List<Guid>();

        foreach (var request in requests)
        {
            var fileId = await CreateFileMetadataEntryAsync(request, cancellationToken);
            fileBaseIds.Add(fileId);
        }

        return fileBaseIds;
    }

    public async Task DeleteFileMetadataAsync(Guid id, CancellationToken cancellationToken)
    {
        var fileBase = await context.FileMetadataEntries
             .FirstOrDefaultAsync(x => x.Id == id, cancellationToken) 
             ?? throw new NotFoundException(nameof(FileMetadata), id);

        await fileStorageService.DeleteFileAsync(fileBase.Path);
        context.FileMetadataEntries.Remove(fileBase);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<DownloadFileResponse> DownloadFileMetadataAsync(Guid id, CancellationToken cancellationToken)
    {
        var fileBase = await context.FileMetadataEntries
           .FirstOrDefaultAsync(x => x.Id == id, cancellationToken) 
           ?? throw new NotFoundException(nameof(FileMetadata), id);

        return new DownloadFileResponse(fileBase.Filename, fileBase.Path, fileBase.ContentType);
    }

    public async Task<DownloadFileResponse> DownloadFileByPathAsync(string path, CancellationToken cancellationToken)
    {
        var fileBase = await context.FileMetadataEntries
            .FirstOrDefaultAsync(f => f.Path == path, cancellationToken)
            ?? throw new NotFoundException(nameof(FileMetadata), path);

        return new DownloadFileResponse(fileBase.Filename, fileBase.Path, fileBase.ContentType);
    }
}
