using MediatR;

namespace TaskTracker.Application.Features.Boards.Commands.ArchiveBoard;

public class ArchiveBoardCommand : IRequest<Result>
{
    public int Id { get; set; }
}
