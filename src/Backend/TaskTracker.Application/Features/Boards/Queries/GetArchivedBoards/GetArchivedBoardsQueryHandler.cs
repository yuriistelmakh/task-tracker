using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.DTOs;
using TaskTracker.Domain.DTOs.Boards;

namespace TaskTracker.Application.Features.Boards.Queries.GetArchivedBoards;

public class GetArchivedBoardsQueryHandler : IRequestHandler<GetArchivedBoardsQuery, Result<PagedResponse<ArchivedBoardDto>>>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public GetArchivedBoardsQueryHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<Result<PagedResponse<ArchivedBoardDto>>> Handle(GetArchivedBoardsQuery request, CancellationToken cancellationToken)
    {
        var uow = _unitOfWorkFactory.Create();

        var boards = await uow.BoardRepository.GetArchivedBoardsAsync(request.UserId, request.Page, request.PageSize);
        var totalCount = await uow.BoardRepository.GetArchivedBoardsCountAsync(request.UserId);

        var archivedBoardDtos = boards.Select(b => new ArchivedBoardDto
        {
            Id = b.Id,
            Title = b.Title,
            BackgroundColor = b.BackgroundColor,
            CreatedAt = b.CreatedAt
        });

        uow.Commit();

        var response = new PagedResponse<ArchivedBoardDto>
        {
            Items = archivedBoardDtos,
            TotalCount = totalCount
        };

        return Result<PagedResponse<ArchivedBoardDto>>.Success(response);
    }
}
