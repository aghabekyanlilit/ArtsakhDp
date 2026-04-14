using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.FileStorages.Models.Commands;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Application._Common.Services;
public class AzureBlobStorageService : IFileStorageService
{
    private readonly string _connectionString;
    private readonly string _containerName;
    private readonly ILogger<AzureBlobStorageService> _logger;
    public AzureBlobStorageService(IConfiguration configuration,
        ILogger<AzureBlobStorageService> logger)
    {
        _connectionString = configuration["FileServiceSettings:AzureBlobStorageConnectionString"]
            ?? throw new ArgumentNullException(nameof(configuration), "Azure Blob Storage connection string is not configured.");

        _containerName = configuration["FileServiceSettings:AzureContainerName"]
            ?? throw new ArgumentNullException(nameof(configuration), "Azure container name is not configured.");

        _logger = logger;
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
        _logger.LogWarning("Blob Download START. Container: {Container}, Path: {Path}",
            _containerName, path);

        var blobServiceClient = new BlobServiceClient(_connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(path);

        _logger.LogWarning("BlobClient created. Uri: {Uri}", blobClient.Uri);

        var exists = await blobClient.ExistsAsync();

        _logger.LogWarning("Blob exists check: {Exists}", exists.Value);

        if (!exists.Value)
        {
            _logger.LogWarning("Blob NOT FOUND. Container: {Container}, Path: {Path}",
                _containerName, path);
        }

        BlobDownloadInfo blobDownloadInfo = await blobClient.DownloadAsync();

        _logger.LogWarning("Blob download started. ContentType: {ContentType}",
         blobDownloadInfo.ContentType);

        MemoryStream memoryStream = new MemoryStream();
        await blobDownloadInfo.Content.CopyToAsync(memoryStream);
        memoryStream.Position = 0;

        _logger.LogWarning("Blob download finished successfully. Size: {Size} bytes",
        memoryStream.Length);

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
