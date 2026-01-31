using MediatR;
using TaskTracker.Domain.DTOs;
using TaskTracker.Domain.DTOs.Boards;

namespace TaskTracker.Application.Features.Boards.Queries.GetArchivedBoards;

public class GetArchivedBoardsQuery : IRequest<Result<PagedResponse<ArchivedBoardDto>>>
{
    public int UserId { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}
