using TaskTracker.Domain;
using TaskTracker.Domain.DTOs.Boards;
using TaskTracker.Domain.DTOs.Users;
using TaskTracker.Services.Abstraction.Interfaces.APIs;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.Services;

public class BoardsService : IBoardsService
{
    private readonly IBoardsApi _boardsApi;
    private readonly ICurrentUserService _userService;

    public BoardsService(IBoardsApi boardsApi, ICurrentUserService userService)
    {
        _boardsApi = boardsApi;
        _userService = userService;
    }

    public async Task<Result<PagedResponse<BoardSummaryDto>>> GetAllAsync(int page, int pageSize)
    {
        var result = await _boardsApi.GetAllAsync(page, pageSize);

        return result.IsSuccessful
            ? Result<PagedResponse<BoardSummaryDto>>.Success(result.Content!)
            : Result<PagedResponse<BoardSummaryDto>>.Failure(result.Error.Content!);
    }

    public async Task<Result<PagedResponse<ArchivedBoardDto>>> GetArchivedAsync(int page, int pageSize)
    {
        var result = await _boardsApi.GetArchivedAsync(page, pageSize);

        return result.IsSuccessful
            ? Result<PagedResponse<ArchivedBoardDto>>.Success(result.Content!)
            : Result<PagedResponse<ArchivedBoardDto>>.Failure(result.Error.Content!);
    }

    public async Task<Result<int>> CreateAsync(CreateBoardRequest request)
    {
        var userId = await _userService.GetUserId();

        if (userId is null)
        {
            return Result<int>.Failure("User id was not found");
        }

        request.CreatedBy = userId.Value;

        var result = await _boardsApi.CreateAsync(request);

        if (!result.IsSuccessful)
        {
            return Result<int>.Failure(result.Error.Message);
        }

        return Result<int>.Success(result.Content);
    }

    public async Task<Result<BoardDetailsDto>> GetAsync(int id)
    {
        var result = await _boardsApi.GetByIdAsync(id);

        return result.IsSuccessful
            ? Result<BoardDetailsDto>.Success(result.Content)
            : Result<BoardDetailsDto>.Failure(result.Error.Message);
    }

    public async Task<Result<int>> GetCountAsync(int userId)
    {
        var result = await _boardsApi.GetBoardsCountAsync(userId);
        return result.IsSuccessful
            ? Result<int>.Success(result.Content)
            : Result<int>.Failure(result.Error.Message);
    }

    public async Task<Result> UpdateAsync(int id, string? title = null, string? description = null, string? color = null)
    {
        var boardResult = await _boardsApi.GetByIdAsync(id);

        if (!boardResult.IsSuccessful)
        {
            return Result.Failure("Board was not found");
        }

        var boardDto = boardResult.Content;

        var userId = await _userService.GetUserId();

        if (userId is null)
        {
            return Result.Failure("User id was not found");
        }

        var request = new UpdateBoardRequest
        {
            Title = title ?? boardDto.Title,
            BackgroundColor = color ?? boardDto.BackgroundColor,
            Description = description ?? boardDto.Description,
            IsArchived = boardDto.IsArchived,
            UpdatedBy = userId.Value,
        };

        request.UpdatedBy = userId.Value;

        var result = await _boardsApi.UpdateAsync(id, request);

        return result.IsSuccessful
            ? Result.Success()
            : Result.Failure(result.Error.Message);
    }

    public async Task<Result> ReorderColumnsAsync(int id, ReorderBoardColumnsRequest request)
    {
        var result = await _boardsApi.ReorderColumnsAsync(id, request);

        return result.IsSuccessful
            ? Result.Success()
            : Result.Failure(result.Error.Message);
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var result = await _boardsApi.DeleteAsync(id);

        return result.IsSuccessful
            ? Result.Success()
            : Result.Failure(result.Error.Message);
    }

    public async Task<Result> ArchiveAsync(int id)
    {
        var result = await _boardsApi.ArchiveAsync(id);

        return result.IsSuccessful
            ? Result.Success()
            : Result.Failure(result.Error.Message);
    }

    public async Task<Result> UnarchiveAsync(int id)
    {
        var result = await _boardsApi.UnarchiveAsync(id);

        return result.IsSuccessful
            ? Result.Success()
            : Result.Failure(result.Error.Message);
    }
}
