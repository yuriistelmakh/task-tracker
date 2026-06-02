using TaskTracker.Domain.DTOs.Boards;

namespace TaskTracker.WebApp.Models.Mapping;

public static class BoardMapping
{
    public static BoardModel ToBoardModel(this BoardSummaryDto dto) =>
        new()
        {
            Id = dto.Id,
            Title = dto.Title,
            BackgroundColor = dto.BackgroundColor,
            MembersCount = dto.MembersCount,
            TasksCount = dto.TasksCount,
            IsArchived = dto.IsArchived,
            IsReadOnly = dto.IsReadOnly,
            Members = dto.Members.Select(m => m.ToUserSummaryModel()).ToList()
        };
}
