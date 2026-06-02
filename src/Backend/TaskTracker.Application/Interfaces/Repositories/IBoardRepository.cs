using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Interfaces.Repositories;

public interface IBoardRepository : IRepository<Board, int>
{
    Task<IEnumerable<Board>> GetReadyForArchivationAsync();
    Task<IEnumerable<Board>> GetAllWithDetailsAsync(int userId, int page, int pageSize);
    Task<int> GetCountAsync(int userId);
    Task<int> GetBoardsCountByUserIdAsync(int userId);
    Task<Board?> GetDetailsAsync(int id);
    Task SetBoardArchivationStatusAsync(int id, ArchivationStatus status);
    Task<Board?> GetBoardTreeAsync(int id);
    Task DeleteArchivedDataAsync(int boardId);
    Task InsertArchivedBoardWithIdentityAsync(Board board);
    Task<IEnumerable<Board>> GetArchivedBoardsAsync(int userId, int page, int pageSize);
    Task<int> GetArchivedBoardsCountAsync(int userId);
    Task<IEnumerable<Board>> GetUsersOwnBoardsAsync(int userId);
}
