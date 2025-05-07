using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Application.FileBases.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhBankLoans.Application._Common.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.FileBases;
public class FileBaseService(
    IApplicationDbContext context,
    IFileService fileService) : IFileBaseService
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

    public List<CreateFileBaseRequest> PrepareFileBaseRequests(List<IFormFile> files)
    {
        var fileBaseRequests = new List<CreateFileBaseRequest>();

        foreach (var file in files)
        {
            var request = new CreateFileBaseRequest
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

    public async Task<List<Guid>> CreateFileBasesAsync(List<CreateFileBaseRequest> requests, FileType fileType, CancellationToken cancellationToken)
    {
        var fileBaseIds = new List<Guid>();

        foreach (var request in requests)
        {
            var path = await fileService.Upload(new UploadFile
            {
                Stream = request.Stream,
                Filename = request.Filename
            });

            var fileBase = new FileBase
            {
                Filename = request.Filename,
                Path = path,
                ContentType = request.ContentType,
                Extenstion = request.Extenstion,
                FileSize = request.FileSize,
                FileType = fileType
            };

            context.FileBases.Add(fileBase);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                fileBaseIds.Add(fileBase.Id);
            }
            catch
            {
                await fileService.DeleteFileAsync(fileBase.Path);
                throw new RestApiResponseException(ErrorMessage.CreateFailed);
            }
        }

        return fileBaseIds;
    }


    public async Task DeleteFileBaseAsync(Guid id, CancellationToken cancellationToken)
    {
        var fileBase = await context.FileBases
             .FirstOrDefaultAsync(x => x.Id == id, cancellationToken) 
             ?? throw new NotFoundException(nameof(FileBase), id);

        await fileService.DeleteFileAsync(fileBase.Path);
        context.FileBases.Remove(fileBase);
        await context.SaveChangesAsync(cancellationToken);
    }
    public async Task<DownloadFileResponse> DownloadFileBaseAsync(Guid id, CancellationToken cancellationToken)
    {
        var fileBase = await context.FileBases
           .FirstOrDefaultAsync(x => x.Id == id, cancellationToken) 
           ?? throw new NotFoundException(nameof(FileBase), id);

        return new DownloadFileResponse(fileBase.Filename, fileBase.Path, fileBase.ContentType);
    }

    public async Task<DownloadFileResponse> DownloadFileByPathAsync(string path, CancellationToken cancellationToken)
    {
        var fileBase = await context.FileBases
            .FirstOrDefaultAsync(f => f.Path == path, cancellationToken)
            ?? throw new NotFoundException(nameof(FileBase), path);

        return new DownloadFileResponse(fileBase.Filename, fileBase.Path, fileBase.ContentType);
    }
}
