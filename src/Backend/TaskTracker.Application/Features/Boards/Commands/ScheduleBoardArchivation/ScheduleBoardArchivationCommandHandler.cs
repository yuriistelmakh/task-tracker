using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Repositories;
using TaskTracker.Application.Interfaces.ServiceBus;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Features.Boards.Commands.ScheduleBoardArchivation;

public class ScheduleBoardArchivationCommandHandler : IRequestHandler<ScheduleBoardArchivationCommand, Result>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly IServiceBusSender _serviceBusSender;

    public ScheduleBoardArchivationCommandHandler(IUnitOfWorkFactory unitOfWorkFactory, IServiceBusSender serviceBusSender)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _serviceBusSender = serviceBusSender;
    }

    public async Task<Result> Handle(ScheduleBoardArchivationCommand request, CancellationToken cancellationToken)
    {
        var uow = _unitOfWorkFactory.Create();

        var boards = await uow.BoardRepository.GetReadyForArchivationAsync();

        foreach (var board in boards)
        {
            await _serviceBusSender.SendMessageAsync(board.Id);
            await uow.BoardRepository.SetBoardArchivationStatusAsync(board.Id, ArchivationStatus.ScheduledForArchivation);
        }

        uow.Commit();

        return Result.Success();
    }
}
