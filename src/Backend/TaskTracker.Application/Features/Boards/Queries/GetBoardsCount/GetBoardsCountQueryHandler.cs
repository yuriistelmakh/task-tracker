using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.UoW;

namespace TaskTracker.Application.Features.Boards.Queries.GetBoardsCount;

public class GetBoardsCountQueryHandler : IRequestHandler<GetBoardsCountQuery, int>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public GetBoardsCountQueryHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<int> Handle(GetBoardsCountQuery request, CancellationToken cancellationToken)
    {
        using var uow = _unitOfWorkFactory.Create();

        var count = await uow.BoardRepository.GetBoardsCountByUserIdAsync(request.UserId);

        return count;
    }
}
