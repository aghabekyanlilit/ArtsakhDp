using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application._Common.Helpers;
public interface IFileMetadataUrlHelper
{
    string GetFileMetadataCopyPath();
}

public class FileMetadataUrlHelper : IFileMetadataUrlHelper
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public FileMetadataUrlHelper(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string GetFileMetadataCopyPath()
    {
        var httpContextRequest = _httpContextAccessor.HttpContext?.Request;
        var baseUri = $"{httpContextRequest?.Scheme}://{httpContextRequest?.Host}";
        return $"{baseUri}/api/FileMetadataEntries/download-by-path";
    }
}

