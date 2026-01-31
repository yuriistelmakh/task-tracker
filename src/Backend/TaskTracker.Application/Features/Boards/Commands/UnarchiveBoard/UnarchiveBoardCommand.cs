using MediatR;

namespace TaskTracker.Application.Features.Boards.Commands.UnarchiveBoard;

public class UnarchiveBoardCommand : IRequest<Result>
{
    public int Id { get; set; }
}
