using TaskTracker.Application.Interfaces.Repositories;
using TaskTracker.Domain.Entities;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using System.Collections.Generic;
using System.Linq;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Persistence.Repositories;

public class BoardRepository : Repository<Board, int>, IBoardRepository
{
    public BoardRepository(IDbTransaction transaction) : base(transaction)
    {
    }

    public async Task<Board?> GetDetailsAsync(int id)
    {
        var sql = @"
            SELECT b.*, u.*
            FROM Boards b
            JOIN ActiveUsers u ON b.CreatedBy = u.Id
            WHERE b.Id = @Id

            SELECT *
            FROM Columns
            WHERE BoardId = @Id
            ORDER BY [Order];

            SELECT t.*
            FROM Tasks t
            JOIN Columns c ON t.ColumnId = c.Id
            WHERE c.BoardId = @Id
            ORDER BY t.[Order];";

        using var multi = await Connection.QueryMultipleAsync(sql, new { id }, transaction: Transaction);

        var board = multi.Read<Board, User, Board>((board, user) =>
        {
            board.Creator = user;
            return board;
        }).FirstOrDefault();

        if (board is not null)
        {
            var columns = await multi.ReadAsync<BoardColumn>();

            var tasks = await multi.ReadAsync<BoardTask>();
            var tasksByColumn = tasks.ToLookup(t => t.ColumnId);

            foreach (var column in columns)
            {
                column.Tasks = tasksByColumn[column.Id].ToList();
            }

            board.Columns = columns.ToList();
        }

        return board;
    }

    public async Task<IEnumerable<Board>> GetAllWithDetailsAsync(int userId, int page, int pageSize)
    {
        var sqlBoards = @"
            SELECT b.*, u.* FROM Boards b
            JOIN BoardMembers bm ON b.Id = bm.BoardId
            JOIN ActiveUsers u ON b.CreatedBy = u.Id
            WHERE b.IsArchived = 0
              AND bm.UserId = @UserId
            ORDER BY b.CreatedAt DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

        var offset = (page - 1) * pageSize;

        var boards = (await Connection.QueryAsync<Board, User, Board>(
            sqlBoards,
            (board, user) =>
            {
                board.Creator = user;
                return board;
            },
            param: new
            {
                UserId = userId,
                Offset = offset,
                PageSize = pageSize
            },
            splitOn: "Id",
            transaction: Transaction
        )).ToList();

        if (boards.Count == 0)
            return boards;

        await LoadBoardDetailsAsync(boards);

        return boards;
    }

    private async Task LoadBoardDetailsAsync(List<Board> boards)
    {
        var boardIds = boards.Select(b => b.Id).ToArray();

        var sqlColumns = @"
        SELECT * FROM Columns
        WHERE BoardId IN @BoardIds
        ORDER BY [Order];";

        var columns = (await Connection.QueryAsync<BoardColumn>(
            sqlColumns,
            new { BoardIds = boardIds },
            transaction: Transaction
        )).ToList();

        var columnIds = columns.Select(c => c.Id).ToArray();

        if (columnIds.Length != 0)
        {
            var sqlTasks = @"
            SELECT *
            FROM Tasks
            WHERE ColumnId IN @ColumnIds
            ORDER BY [Order];";

            var tasks = (await Connection.QueryAsync<BoardTask>(
                sqlTasks,
                new { ColumnIds = columnIds },
                transaction: Transaction
            )).ToList();

            var tasksByColumn = tasks.ToLookup(t => t.ColumnId);

            foreach (var column in columns)
            {
                column.Tasks = tasksByColumn[column.Id].ToList();
            }
        }

        var sqlMembers = @"
        SELECT m.BoardId, u.* FROM BoardMembers m
        JOIN ActiveUsers u ON m.UserId = u.Id
        WHERE m.BoardId IN @BoardIds";

        var membersResult = (await Connection.QueryAsync<int, User, (int BoardId, User User)>(
            sqlMembers,
            (boardId, user) => (boardId, user),
            new { BoardIds = boardIds },
            splitOn: "Id",
            transaction: Transaction
        )).ToList();

        var columnsByBoard = columns.ToLookup(c => c.BoardId);
        var membersByBoard = membersResult.ToLookup(x => x.BoardId, x => x.User);

        foreach (var board in boards)
        {
            board.Columns = columnsByBoard[board.Id].ToList();
            board.Members = membersByBoard[board.Id].ToList();
        }
    }

    public async Task<int> GetMembersCountAsync(int id)
    {
        var sql = @"
            SELECT COUNT(*)
            FROM BoardMembers
            WHERE BoardId = @BoardId
        ";

        var count = await Connection.ExecuteScalarAsync<int>(sql, new { BoardId = id }, transaction: Transaction);

        return count;
    }

    public async Task<int> GetCountAsync(int userId)
    {
        var sql = @"
            SELECT COUNT(*)
            FROM Boards b
            JOIN BoardMembers bm ON b.Id = bm.BoardId
            WHERE bm.UserId = @UserId
        ";

        var count = await Connection.ExecuteScalarAsync<int>(sql, new { userId }, transaction: Transaction);

        return count;
    }

    public async Task<int> GetBoardsCountByUserIdAsync(int userId)
    {
        var sql = @"
            SELECT COUNT(*)
            FROM Boards b
            WHERE CreatedBy = @UserId AND IsArchived = 0
        ";

        var count = await Connection.ExecuteScalarAsync<int>(sql, new { userId }, transaction: Transaction);

        return count;
    }

    public async Task<IEnumerable<Board>> GetReadyForArchivationAsync()
    {
        var sql = @"
            SELECT b.*
            FROM Boards b
            WHERE b.IsArchived = 1 AND
                  b.ArchivationStatus = 1";

        var boards = await Connection.QueryAsync<Board>(sql, transaction: Transaction);

        return boards;
    }

    public async Task SetBoardArchivationStatusAsync(int id, ArchivationStatus status)
    {
        var sql = @"
                UPDATE Boards
                SET ArchivationStatus = @Status
                WHERE Id = @Id
            ";

        await Connection.ExecuteAsync(sql, new { Id = id, Status = status }, transaction: Transaction);
    }

    public async Task<Board?> GetBoardTreeAsync(int id)
    {
        var sqlBoard = @"
                SELECT b.*
                FROM Boards b
                WHERE b.Id = @Id";

        var board = (await Connection.QueryAsync<Board>(
            sqlBoard,
            new { Id = id },
            transaction: Transaction
        )).FirstOrDefault();

        if (board is null)
        {
            return null;
        }

        var sqlBoardMembers = @"
                SELECT bm.*
                FROM BoardMembers bm
                WHERE bm.BoardId = @BoardId";

        var boardMembers = await Connection.QueryAsync<BoardMember>(
            sqlBoardMembers,
            new { BoardId = id },
            transaction: Transaction
        );

        var sqlColumns = @"
                SELECT *
                FROM Columns
                WHERE BoardId = @BoardId
                ORDER BY [Order]";

        var columns = (await Connection.QueryAsync<BoardColumn>(
            sqlColumns,
            new { BoardId = id },
            transaction: Transaction
        )).ToList();

        var columnIds = columns.Select(c => c.Id).ToArray();

        if (columnIds.Length > 0)
        {
            var sqlTasks = @"
                    SELECT *
                    FROM Tasks
                    WHERE ColumnId IN @ColumnIds
                    ORDER BY [Order]";

            var tasks = (await Connection.QueryAsync<BoardTask>(
                sqlTasks,
                new { ColumnIds = columnIds },
                transaction: Transaction
            )).ToList();

            var taskIds = tasks.Select(t => t.Id).ToArray();

            if (taskIds.Length > 0)
            {
                var sqlAttachments = @"
                        SELECT a.*
                        FROM Attachments a
                        WHERE a.TaskId IN @TaskIds";

                var attachments = await Connection.QueryAsync<Attachment>(
                    sqlAttachments,
                    new { TaskIds = taskIds },
                    transaction: Transaction
                );

                var sqlComments = @"
                        SELECT c.*
                        FROM Comments c
                        WHERE c.TaskId IN @TaskIds
                        ORDER BY c.CreatedAt";

                var comments = await Connection.QueryAsync<Comment>(
                    sqlComments,
                    new { TaskIds = taskIds },
                    transaction: Transaction
                );

                var attachmentsByTask = attachments.ToLookup(a => a.TaskId);
                var commentsByTask = comments.ToLookup(c => c.TaskId);

                foreach (var task in tasks)
                {
                    task.Attachments = attachmentsByTask[task.Id].ToList();
                    task.Comments = commentsByTask[task.Id].ToList();
                }
            }

            var tasksByColumn = tasks.ToLookup(t => t.ColumnId);

            foreach (var column in columns)
            {
                column.Tasks = tasksByColumn[column.Id].ToList();
            }
        }

        var sqlInvitations = @"
                            SELECT *
                            FROM Invitations
                            WHERE BoardId = @BoardId
                            ORDER BY CreatedAt DESC";

        var invitations = await Connection.QueryAsync<Invitation>(
            sqlInvitations,
            new { BoardId = id },
            transaction: Transaction
        );

        board.Columns = columns;
        board.BoardMembers = boardMembers.ToList();
        board.Invitations = invitations.ToList();

        return board;
    }

    public async Task DeleteArchivedDataAsync(int boardId)
    {
        var sqlDeleteComments = @"
            DELETE FROM Comments
            WHERE TaskId IN (
                SELECT t.Id 
                FROM Tasks t
                INNER JOIN Columns col ON t.ColumnId = col.Id
                WHERE col.BoardId = @BoardId
            )";

        await Connection.ExecuteAsync(sqlDeleteComments, new { BoardId = boardId }, transaction: Transaction);

        var sqlDeleteAttachments = @"
            DELETE FROM Attachments
            WHERE TaskId IN (
                SELECT t.Id 
                FROM Tasks t
                INNER JOIN Columns col ON t.ColumnId = col.Id
                WHERE col.BoardId = @BoardId
            )";

        await Connection.ExecuteAsync(sqlDeleteAttachments, new { BoardId = boardId }, transaction: Transaction);

        var sqlDeleteTasks = @"
            DELETE FROM Tasks
            WHERE ColumnId IN (
                SELECT Id 
                FROM Columns
                WHERE BoardId = @BoardId
            )";

        await Connection.ExecuteAsync(sqlDeleteTasks, new { BoardId = boardId }, transaction: Transaction);

        var sqlDeleteColumns = @"
            DELETE FROM Columns
            WHERE BoardId = @BoardId";

        await Connection.ExecuteAsync(sqlDeleteColumns, new { BoardId = boardId }, transaction: Transaction);

        var sqlDeleteInvitations = @"
            DELETE FROM Invitations
            WHERE BoardId = @BoardId";

        await Connection.ExecuteAsync(sqlDeleteInvitations, new { BoardId = boardId }, transaction: Transaction);

        var sqlDeleteBoardMembers = @"
            DELETE FROM BoardMembers
            WHERE BoardId = @BoardId";

        await Connection.ExecuteAsync(sqlDeleteBoardMembers, new { BoardId = boardId }, transaction: Transaction);
    }

    // Can't do it with multiple basic inserts cause I need to set IDENTITY_INSERT ON/OFF for each table
    public async Task InsertArchivedBoardWithIdentityAsync(Board board)
    {
        if (board.BoardMembers?.Count > 0)
        {
            await Connection.ExecuteAsync("SET IDENTITY_INSERT BoardMembers ON", transaction: Transaction);

            var sqlBoardMembers = @"
                        INSERT INTO BoardMembers (Id, BoardId, UserId, Role, JoinedAt)
                        VALUES (@Id, @BoardId, @UserId, @Role, @JoinedAt)";

            foreach (var member in board.BoardMembers)
            {
                await Connection.ExecuteAsync(sqlBoardMembers, new
                {
                    member.Id,
                    member.BoardId,
                    member.UserId,
                    member.Role,
                    member.JoinedAt
                }, transaction: Transaction);
            }

            await Connection.ExecuteAsync("SET IDENTITY_INSERT BoardMembers OFF", transaction: Transaction);
        }

        if (board.Invitations?.Count > 0)
        {
            await Connection.ExecuteAsync("SET IDENTITY_INSERT Invitations ON", transaction: Transaction);

            var sqlInvitations = @"
                        INSERT INTO Invitations (Id, InviterId, InviteeId, BoardId, Role, CreatedAt, IsAnswered)
                        VALUES (@Id, @InviterId, @InviteeId, @BoardId, @Role, @CreatedAt, @IsAnswered)";

            foreach (var invitation in board.Invitations)
            {
                await Connection.ExecuteAsync(sqlInvitations, new
                {
                    invitation.Id,
                    invitation.InviterId,
                    invitation.InviteeId,
                    invitation.BoardId,
                    invitation.Role,
                    invitation.CreatedAt,
                    invitation.IsAnswered
                }, transaction: Transaction);
            }

            await Connection.ExecuteAsync("SET IDENTITY_INSERT Invitations OFF", transaction: Transaction);
        }

        if (board.Columns?.Count > 0)
        {
            await Connection.ExecuteAsync("SET IDENTITY_INSERT Columns ON", transaction: Transaction);

            var sqlColumns = @"
                        INSERT INTO Columns (Id, BoardId, Title, [Order], CreatedAt, CreatedBy, UpdatedAt, UpdatedBy)
                        VALUES (@Id, @BoardId, @Title, @Order, @CreatedAt, @CreatedBy, @UpdatedAt, @UpdatedBy)";

            foreach (var column in board.Columns)
            {
                await Connection.ExecuteAsync(sqlColumns, new
                {
                    column.Id,
                    column.BoardId,
                    column.Title,
                    column.Order,
                    column.CreatedAt,
                    column.CreatedBy,
                    column.UpdatedAt,
                    column.UpdatedBy
                }, transaction: Transaction);
            }

            await Connection.ExecuteAsync("SET IDENTITY_INSERT Columns OFF", transaction: Transaction);

            foreach (var column in board.Columns)
            {
                if (column.Tasks?.Count > 0)
                {
                    await Connection.ExecuteAsync("SET IDENTITY_INSERT Tasks ON", transaction: Transaction);

                    var sqlTasks = @"
                                INSERT INTO Tasks (Id, ColumnId, Title, Description, Priority, DueDate, [Order], AssigneeId, IsComplete, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy)
                                VALUES (@Id, @ColumnId, @Title, @Description, @Priority, @DueDate, @Order, @AssigneeId, @IsComplete, @CreatedAt, @CreatedBy, @UpdatedAt, @UpdatedBy)";

                    foreach (var task in column.Tasks)
                    {
                        await Connection.ExecuteAsync(sqlTasks, new
                        {
                            task.Id,
                            task.ColumnId,
                            task.Title,
                            task.Description,
                            task.Priority,
                            task.DueDate,
                            task.Order,
                            task.AssigneeId,
                            task.IsComplete,
                            task.CreatedAt,
                            task.CreatedBy,
                            task.UpdatedAt,
                            task.UpdatedBy
                        }, transaction: Transaction);
                    }

                    await Connection.ExecuteAsync("SET IDENTITY_INSERT Tasks OFF", transaction: Transaction);

                    foreach (var task in column.Tasks)
                    {
                        if (task.Attachments?.Count > 0)
                        {
                            await Connection.ExecuteAsync("SET IDENTITY_INSERT Attachments ON", transaction: Transaction);

                            var sqlAttachments = @"
                                        INSERT INTO Attachments (Id, TaskId, CreatedBy, CreatedAt, FileUrl, Name, SizeKB)
                                        VALUES (@Id, @TaskId, @CreatedBy, @CreatedAt, @FileUrl, @Name, @SizeKB)";

                            foreach (var attachment in task.Attachments)
                            {
                                await Connection.ExecuteAsync(sqlAttachments, new
                                {
                                    attachment.Id,
                                    attachment.TaskId,
                                    attachment.CreatedBy,
                                    attachment.CreatedAt,
                                    attachment.FileUrl,
                                    attachment.Name,
                                    attachment.SizeKB
                                }, transaction: Transaction);
                            }

                            await Connection.ExecuteAsync("SET IDENTITY_INSERT Attachments OFF", transaction: Transaction);
                        }

                        if (task.Comments?.Count > 0)
                        {
                            await Connection.ExecuteAsync("SET IDENTITY_INSERT Comments ON", transaction: Transaction);

                            var sqlComments = @"
                                        INSERT INTO Comments (Id, Content, TaskId, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy)
                                        VALUES (@Id, @Content, @TaskId, @CreatedAt, @CreatedBy, @UpdatedAt, @UpdatedBy)";

                            foreach (var comment in task.Comments)
                            {
                                await Connection.ExecuteAsync(sqlComments, new
                                {
                                    comment.Id,
                                    comment.Content,
                                    comment.TaskId,
                                    comment.CreatedAt,
                                    comment.CreatedBy,
                                    comment.UpdatedAt,
                                    comment.UpdatedBy
                                }, transaction: Transaction);
                            }

                            await Connection.ExecuteAsync("SET IDENTITY_INSERT Comments OFF", transaction: Transaction);
                        }
                    }
                }
            }
        }
    }

    public async Task<IEnumerable<Board>> GetArchivedBoardsAsync(int userId, int page, int pageSize)
    {
        var sql = @"
            SELECT b.*
            FROM Boards b
            WHERE b.IsArchived = 1 AND b.CreatedBy = @UserId
            ORDER BY b.CreatedAt DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

        var offset = (page - 1) * pageSize;

        return await Connection.QueryAsync<Board>(sql, new
        {
            UserId = userId,
            Offset = offset,
            PageSize = pageSize
        }, transaction: Transaction);
    }

    public async Task<int> GetArchivedBoardsCountAsync(int userId)
    {
        var sql = @"
            SELECT COUNT(*)
            FROM Boards b
            WHERE b.IsArchived = 1 AND b.CreatedBy = @UserId";

        return await Connection.ExecuteScalarAsync<int>(sql, new { UserId = userId }, transaction: Transaction);
    }

    public async Task<IEnumerable<Board>> GetUsersOwnBoardsAsync(int userId)
    {
        var sql = @"
            SELECT b.*
            FROM Boards b
            JOIN BoardMembers bm ON b.Id = bm.BoardId
            WHERE bm.UserId = @UserId AND bm.Role = 3 AND b.IsArchived = 0
            ORDER BY b.CreatedAt DESC";
        return await Connection.QueryAsync<Board>(sql, new { UserId = userId }, transaction: Transaction);
    }
}
