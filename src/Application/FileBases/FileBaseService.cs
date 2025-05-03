using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Application.FileBases.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhBankLoans.Application._Common.Constants;

namespace ArtsakhApp.Application.FileBases;
public class FileBaseService(
    IApplicationDbContext context,
    IFileService fileService) : IFileBaseService
{
    public async Task<Guid> CreateFileBaseAsync(CreateFileBaseRequest request, CancellationToken cancellationToken)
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
            FileType = request.FileType
        };

        context.FileBases.Add(fileBase);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await fileService.DeleteFileAsync(fileBase.Path);
            throw new RestApiResponseException(ErrorMessage.CreateFailed);
        }

        return fileBase.Id;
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
}
