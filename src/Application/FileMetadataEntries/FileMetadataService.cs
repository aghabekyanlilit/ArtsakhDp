using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.FileStorages.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Serilog;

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

    public async Task<List<Guid>> CreateFileMetadataEntriesAsync(List<CreateFileMetadataCommand> requests, CancellationToken cancellationToken)
    {
        var fileBaseIds = new List<Guid>();

        foreach (var request in requests)
        {
            var id = await CreateFileMetadataEntryAsync(request, cancellationToken);
            fileBaseIds.Add(id);
        }

        return fileBaseIds;
    }

    public async Task<Guid> CreateFileMetadataEntryAsync(CreateFileMetadataCommand request, CancellationToken cancellationToken)
    {
        var path = await fileStorageService.Upload(new UploadFileCommand { Stream = request.Stream, Filename = request.Filename });

        var fileBase = new FileMetadata
        {
            Filename = request.Filename,
            Path = path,
            ContentType = request.ContentType,
            Extenstion = request.Extenstion,
            FileSize = request.FileSize,
            Status = FileStatus.Temporary
        };

        context.FileMetadataEntries.Add(fileBase);

        await context.SaveChangesAsync(cancellationToken);

        return fileBase.Id;
    }

    public async Task DeleteFileMetadataAsync(Guid id, CancellationToken cancellationToken)
    {
        var fileBase = await context.FileMetadataEntries
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (fileBase == null)
            return;

        fileBase.Status = FileStatus.Deleted;
    }

    public async Task ConfirmFileMetadataEntriesAsync(List<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids == null || !ids.Any())
            return;

        var entries = await context.FileMetadataEntries
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);

        foreach (var entry in entries)
        {
            entry.Status = FileStatus.Active;
        }
    }

    public async Task ConfirmFileMetadataEntryAsync(Guid id, CancellationToken cancellationToken)
    {
        var entry = await context.FileMetadataEntries
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entry != null)
        {
            entry.Status = FileStatus.Active;
        }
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
            .FirstOrDefaultAsync(x => x.Path == path, cancellationToken)
            ?? throw new NotFoundException(nameof(FileMetadata), path);

        return new DownloadFileResponse(fileBase.Filename, fileBase.Path, fileBase.ContentType);
    }
}
