using System;
using System.Text.Json;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using TaskTracker.Application.Interfaces.Archivation;
using TaskTracker.Application.Interfaces.BlobStorage;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Archiver;

public class ArchiveBoardFunction
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IArchivationLogService _archivationLogService;

    public ArchiveBoardFunction(
        IUnitOfWorkFactory unitOfWorkFactory,
        IBlobStorageService blobStorageService,
        IArchivationLogService archivationLogService)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _blobStorageService = blobStorageService;
        _archivationLogService = archivationLogService;
    }

    [Function(nameof(ArchiveBoardFunction))]
    public async Task Run(
        [ServiceBusTrigger("archivation-queue", Connection = "ServiceBus")]
        string messageBody)
    {
        var uow = _unitOfWorkFactory.Create();

        if (!int.TryParse(messageBody, out int boardId))
        {
            await _archivationLogService.LogMessage(new ArchivationLog
            {
                BoardId = boardId,
                Status = ArchivationCompletionStatus.Failure,
                Timestamp = DateTime.UtcNow,
                ErrorMessage = "BoardId could not be parsed from message body"
            });
            return;
        }

        try
        {
            var fullBoard = await uow.BoardRepository.GetBoardTreeAsync(boardId);

            if (fullBoard is null)
            {
                await _archivationLogService.LogMessage(new ArchivationLog
                {
                    BoardId = boardId,
                    Status = ArchivationCompletionStatus.Failure,
                    Timestamp = DateTime.UtcNow,
                    ErrorMessage = "Error while getting all board data from database"
                });
                return;
            }

            var json = JsonSerializer.Serialize(fullBoard);

            var url = await _blobStorageService.UploadArchivedBoardJsonToStorage(json, boardId);

            await uow.BoardRepository.DeleteArchivedDataAsync(boardId);

            await uow.BoardRepository.SetBoardArchivationStatusAsync(boardId, ArchivationStatus.Archived);

            await _archivationLogService.LogMessage(new ArchivationLog
            {
                BoardId = boardId,
                Status = ArchivationCompletionStatus.Success,
                Timestamp = DateTime.UtcNow,
                BlobUrl = url
            });

            uow.Commit();
        }
        catch (Exception ex)
        {
            await _archivationLogService.LogMessage(new ArchivationLog
            {
                BoardId = boardId,
                Status = ArchivationCompletionStatus.Failure,
                Timestamp = DateTime.UtcNow,
                ErrorMessage = ex.Message
            });
            throw;
        }
    }
}