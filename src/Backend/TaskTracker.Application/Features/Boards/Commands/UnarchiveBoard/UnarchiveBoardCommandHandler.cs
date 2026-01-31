using MediatR;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.BlobStorage;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Features.Boards.Commands.UnarchiveBoard;

public class UnarchiveBoardCommandHandler : IRequestHandler<UnarchiveBoardCommand, Result>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly IBlobStorageService _blobStorageService;

    public UnarchiveBoardCommandHandler(IUnitOfWorkFactory unitOfWorkFactory, IBlobStorageService blobStorageService)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _blobStorageService = blobStorageService;
    }

    public async Task<Result> Handle(UnarchiveBoardCommand request, CancellationToken cancellationToken)
    {
        var uow = _unitOfWorkFactory.Create();

        var existingBoard = await uow.BoardRepository.GetAsync(request.Id);

        if (existingBoard is null)
        {
            return Result.NotFound($"Board with ID {request.Id} not found.");
        }

        if (existingBoard.ArchivationStatus == ArchivationStatus.Archived)
        {
            var archivedData = await _blobStorageService.DownloadArchivedBoardJsonAsync(existingBoard.Id);

            if (archivedData is null)
            {
                return Result.Failure($"Archived data for Board ID {request.Id} not found in the storage.");
            }

            var board = JsonSerializer.Deserialize<Board>(archivedData.Json);

            if (board is null)
            {
                return Result.Failure("Failed to deserialize archived board data.");
            }

            await uow.BoardRepository.InsertArchivedBoardWithIdentityAsync(board);
            await _blobStorageService.DeleteArchivedBoardBlobAsync(archivedData.BlobName);
        }

        existingBoard.IsArchived = false;

        await uow.BoardRepository.UpdateAsync(existingBoard);

        uow.Commit();

        return Result.Success();
    }
}
