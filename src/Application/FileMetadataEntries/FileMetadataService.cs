using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Models;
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
    //public async Task<Guid> CreateFileBaseAsync(CreateFileBaseRequest request, CancellationToken cancellationToken)
    //{
    //    var path = await fileService.Upload(new UploadFile
    //    {
    //        Stream = request.Stream,
    //        Filename = request.Filename
    //    });

    //    var fileBase = new FileBase
    //    {
    //        Filename = request.Filename,
    //        Path = path,
    //        ContentType = request.ContentType,
    //        Extenstion = request.Extenstion,
    //        FileSize = request.FileSize,
    //        FileType = request.FileType
    //    };

    //    context.FileBases.Add(fileBase);

    //    try
    //    {
    //        await context.SaveChangesAsync(cancellationToken);
    //    }
    //    catch
    //    {
    //        await fileService.DeleteFileAsync(fileBase.Path);
    //        throw new RestApiResponseException(ErrorMessage.CreateFailed);
    //    }

    //    return fileBase.Id;
    //}
    //public async Task<Guid> CreateFileBaseAsync(IFormFile file, FileType fileType, CancellationToken cancellationToken)
    //{
    //    var request = new CreateFileBaseRequest
    //    {
    //        Stream = file.OpenReadStream(),
    //        Filename = file.FileName,
    //        ContentType = file.ContentType,
    //        Extenstion = Path.GetExtension(file.FileName),
    //        FileSize = file.Length,
    //        FileType = fileType
    //    };

    //    return await CreateFileBaseAsync(request, cancellationToken);
    //}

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

    public async Task<List<Guid>> CreateFileMetadataEntriesAsync(List<CreateFileMetadataCommand> requests, CancellationToken cancellationToken)
    {
        var fileBaseIds = new List<Guid>();

        foreach (var request in requests)
        {
            var path = await fileStorageService.Upload(new UploadFileCommand
            {
                Stream = request.Stream,
                Filename = request.Filename
            });

            var fileBase = new FileMetadata
            {
                Filename = request.Filename,
                Path = path,
                ContentType = request.ContentType,
                Extenstion = request.Extenstion,
                FileSize = request.FileSize,
            };

            context.FileMetadataEntries.Add(fileBase);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                fileBaseIds.Add(fileBase.Id);
            }
            catch
            {
                await fileStorageService.DeleteFileAsync(fileBase.Path);
                throw new RestApiResponseException(ErrorMessage.CreateFailed);
            }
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
