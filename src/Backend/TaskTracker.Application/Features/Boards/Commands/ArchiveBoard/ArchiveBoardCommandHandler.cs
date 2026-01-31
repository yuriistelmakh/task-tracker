using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Features.Boards.Commands.ArchiveBoard;

public class ArchiveBoardCommandHandler : IRequestHandler<ArchiveBoardCommand, Result>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public ArchiveBoardCommandHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<Result> Handle(ArchiveBoardCommand request, CancellationToken cancellationToken)
    {
        var uow = _unitOfWorkFactory.Create();

        var board = await uow.BoardRepository.GetAsync(request.Id);

        if (board is null)
        {
            return Result.NotFound($"Board with id {request.Id} not found.");
        }

        board.IsArchived = true;
        board.ArchivationStatus = ArchivationStatus.ScheduledForArchivation;

        await uow.BoardRepository.UpdateAsync(board);

        uow.Commit();

        return Result.Success();
    }
}
