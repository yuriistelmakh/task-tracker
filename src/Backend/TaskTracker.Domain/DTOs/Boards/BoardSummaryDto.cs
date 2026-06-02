using System.Collections.Generic;
using TaskTracker.Domain.DTOs.Users;

namespace TaskTracker.Domain.DTOs.Boards;

public class BoardSummaryDto
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string BackgroundColor { get; set; }

    public bool IsArchived { get; set; }

    public bool IsReadOnly { get; set; }

    public int TasksCount { get; set; }

    public int MembersCount { get; set; }

    public List<UserSummaryDto> Members { get; set; } = [];
}
