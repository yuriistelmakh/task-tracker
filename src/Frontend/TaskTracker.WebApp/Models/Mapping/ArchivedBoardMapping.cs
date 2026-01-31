using TaskTracker.Domain.DTOs.Boards;
using TaskTracker.WebApp.Models;

namespace TaskTracker.WebApp.Models.Mapping;

public static class ArchivedBoardMapping
{
    public static ArchivedBoardModel ToArchivedBoardModel(this ArchivedBoardDto dto)
    {
        return new ArchivedBoardModel
        {
            Id = dto.Id,
            Title = dto.Title,
            BackgroundColor = dto.BackgroundColor
        };
    }
}
