using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;

namespace ArtsakhApp.Application.ProfilePhotos;
public interface IProfilePhotoService
{
    Task<FileMetadataResponse?> GetProfilePhotoAsync(CancellationToken cancellationToken);
    Task<FileMetadataResponse> UploadProfilePhotoAsync(CreateFileMetadataCommand request, CancellationToken cancellationToken);
    Task<FileMetadataResponse> ChangeProfilePhotoAsync(CreateFileMetadataCommand request, CancellationToken cancellationToken);
    Task DeleteProfilePhotoAsync(CancellationToken cancellationToken);
}
