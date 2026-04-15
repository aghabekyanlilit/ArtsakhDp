using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;

namespace ArtsakhApp.Application.ProfilePhotos;
public class ProfilePhotoService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService) : IProfilePhotoService
{
    public async Task<FileMetadataResponse?> GetProfilePhotoAsync()
    {
        var user = await context.Users
         .Include(u => u.ProfilePhoto)
         .FirstOrDefaultAsync(u => u.Id == currentUserService.Id);

        if (user?.ProfilePhoto == null)
            return null;

        var file = user.ProfilePhoto;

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
        var userId = currentUserService.Id ?? throw new InvalidOperationException("UserId is missing.");
        var fileId = await fileMetadataService.CreateFileMetadataEntryAsync(request, cancellationToken);
        await fileMetadataService.ConfirmFileMetadataEntryAsync(fileId, cancellationToken);

        var file = await context.FileMetadataEntries.FindAsync(new object[] { fileId }, cancellationToken)
            ?? throw new InvalidOperationException("File metadata entry not found.");

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        user.ProfilePhotoId = fileId;
        await context.SaveChangesAsync(cancellationToken);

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
        var userId = currentUserService.Id ?? throw new InvalidOperationException("UserId is missing.");
        var user = await context.Users
            .Include(u => u.ProfilePhoto)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        if (user.ProfilePhotoId != null)
        {
            await fileMetadataService.DeleteFileMetadataAsync(user.ProfilePhotoId.Value, cancellationToken);
            user.ProfilePhotoId = null;
        }

        var fileId = await fileMetadataService.CreateFileMetadataEntryAsync(request, cancellationToken);
        await fileMetadataService.ConfirmFileMetadataEntryAsync(fileId, cancellationToken);
        user.ProfilePhotoId = fileId;

        await context.SaveChangesAsync(cancellationToken);

        var fileEntity = await context.FileMetadataEntries.FindAsync(new object[] { fileId }, cancellationToken)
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
        var userId = currentUserService.Id ?? throw new InvalidOperationException("UserId is missing.");
        var user = await context.Users
            .Include(u => u.ProfilePhoto)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        if (user.ProfilePhotoId != null)
        {
            await fileMetadataService.DeleteFileMetadataAsync(user.ProfilePhotoId.Value, cancellationToken);
            user.ProfilePhotoId = null;

            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
