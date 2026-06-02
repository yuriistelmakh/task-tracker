using MediatR;

namespace TaskTracker.Application.Features.Boards.Queries.GetBoardsCount;

public class GetBoardsCountQuery : IRequest<int>
{
    public int UserId { get; set; }
}
