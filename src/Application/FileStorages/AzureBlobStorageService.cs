using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.FileStorages.Models.Commands;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;

namespace ArtsakhApp.Application._Common.Services;
public class AzureBlobStorageService : IFileStorageService
{
    private readonly string _connectionString;
    private readonly string _containerName;

    public AzureBlobStorageService(IConfiguration configuration)
    {
        _connectionString = configuration["FileServiceSettings:AzureBlobStorageConnectionString"]
            ?? throw new ArgumentNullException(nameof(configuration), "Azure Blob Storage connection string is not configured.");

        _containerName = configuration["FileServiceSettings:AzureContainerName"]
            ?? throw new ArgumentNullException(nameof(configuration), "Azure container name is not configured.");
    }

    public async Task<string> Upload(UploadFileCommand request)
    {

        var blobServiceClient = new BlobServiceClient(_connectionString);

        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);

        //Todo , throw 
        // await containerClient.CreateIfNotExistsAsync();

        var fileName =
            $"{Path.GetFileNameWithoutExtension(request.Filename)}{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(request.Filename)}";
        var blobClient = containerClient
            .GetBlobClient(fileName);

        await using (request.Stream)
        {
            await blobClient.UploadAsync(request.Stream, true);
        }

        return fileName;
    }

    public async Task<MemoryStream> Download(string path)
    {
        var blobServiceClient = new BlobServiceClient(_connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(path);

        BlobDownloadInfo blobDownloadInfo = await blobClient.DownloadAsync();

        MemoryStream memoryStream = new MemoryStream();
        await blobDownloadInfo.Content.CopyToAsync(memoryStream);
        memoryStream.Position = 0;

        return memoryStream;
    }

    public async Task DeleteFileAsync(string path)
    {
        var blobServiceClient = new BlobServiceClient(_connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(path);
        await blobClient.DeleteIfExistsAsync();
    }
}
