using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using TaskTracker.Domain.DTOs.BlobStorage;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Interfaces.BlobStorage;

public interface IBlobStorageService
{
    Task<bool> DeleteBlobAsync(string blobName, BlobContainerType container);
    Task<string> UploadAvatarAsync(IFormFile file, int userId);
    Task<string> UploadArchivedBoardJsonToStorage(string json, int boardId);
    Task<string> UploadTaskAttachmentAsync(IFormFile file, int taskId);
    Task<ArchivedBoardData?> DownloadArchivedBoardJsonAsync(int boardId);
    Task<bool> DeleteArchivedBoardBlobAsync(string blobName);
}
