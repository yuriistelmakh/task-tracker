using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Configuration;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using TaskTracker.Application;
using TaskTracker.Application.Interfaces.BlobStorage;
using TaskTracker.Domain.DTOs.BlobStorage;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Infrastructure.BlobStorage;

public class BlobStorageService : IBlobStorageService
{
    private const string AvatarFolderName = "avatars";
    private const string AttachmentsFolderName = "task-attachments";
    private const string ArchiveBoardsFolderName = "archived-boards";

    private readonly BlobServiceClient _serviceClient;

    public BlobStorageService(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("AzureStorage");
        _serviceClient = new BlobServiceClient(connectionString);
    }

    public async Task<bool> DeleteBlobAsync(string blobName, BlobContainerType container)
    {
        var containerClient = GetContainerClient(container);
        var blobClient = containerClient.GetBlobClient(blobName);

        var exists = await blobClient.ExistsAsync();

        if (!exists)
        {
            return false;
        }

        await blobClient.DeleteAsync();
        return true;
    }

    public async Task<string> UploadAvatarAsync(
        IFormFile file,
        int userId)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(AvatarFolderName);

        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

        var fileName = $"{userId}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var blobClient = containerClient.GetBlobClient(fileName);

        var blobHttpHeader = new BlobHttpHeaders { ContentType = file.ContentType };

        await using var stream = file.OpenReadStream();
        await blobClient.UploadAsync(stream, new BlobUploadOptions { HttpHeaders = blobHttpHeader });

        return blobClient.Uri.ToString();
    }

    public async Task<string> UploadTaskAttachmentAsync(
        IFormFile file,
        int taskId)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(AttachmentsFolderName);

        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

        var fileName = $"{taskId}/{Guid.NewGuid()}_{file.FileName}";
        var blobClient = containerClient.GetBlobClient(fileName);

        var blobHttpHeader = new BlobHttpHeaders { ContentType = file.ContentType };

        await using var stream = file.OpenReadStream();
        await blobClient.UploadAsync(stream, new BlobUploadOptions { HttpHeaders = blobHttpHeader });

        return blobClient.Uri.ToString();
    }

    public async Task<string> UploadArchivedBoardJsonToStorage(
        string json,
        int boardId)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(ArchiveBoardsFolderName);

        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

        var fileName = $"{boardId}_{Guid.NewGuid()}.json";
        var blobClient = containerClient.GetBlobClient(fileName);

        var blobHttpHeader = new BlobHttpHeaders { ContentType = "application/json" };

        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
        await blobClient.UploadAsync(stream, new BlobUploadOptions { HttpHeaders = blobHttpHeader });

        return blobClient.Uri.ToString();
    }

    public async Task<ArchivedBoardData?> DownloadArchivedBoardJsonAsync(int boardId)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(ArchiveBoardsFolderName);

        var prefix = $"{boardId}_";

        BlobItem? targetBlobItem = null;

        var options = new GetBlobsOptions { Prefix = prefix };

        await foreach (var blobItem in containerClient.GetBlobsAsync(options))
        {
            targetBlobItem = blobItem;
            break;
        }

        if (targetBlobItem is null)
        {
            return null;
        }

        var blobClient = containerClient.GetBlobClient(targetBlobItem.Name);

        var response = await blobClient.DownloadContentAsync();

        return new ArchivedBoardData
        {
            Json = response.Value.Content.ToString(),
            BlobName = targetBlobItem.Name
        };
    }

    public async Task<bool> DeleteArchivedBoardBlobAsync(string blobName)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(ArchiveBoardsFolderName);
        var blobClient = containerClient.GetBlobClient(blobName);

        var exists = await blobClient.ExistsAsync();

        if (!exists)
        {
            return false;
        }

        await blobClient.DeleteAsync();
        return true;
    }

    private BlobContainerClient GetContainerClient(BlobContainerType container)
    {
        var containerName = container switch
        {
            BlobContainerType.Avatars => "avatars",
            BlobContainerType.TaskAttachments => "task-attachments",
            _ => throw new ArgumentOutOfRangeException(nameof(container), container, null)
        };

        return _serviceClient.GetBlobContainerClient(containerName);
    }
}
