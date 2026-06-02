using System;
using System.Collections.Generic;
using TaskTracker.Domain.DTOs.Columns;
using TaskTracker.Domain.DTOs.Users;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.DTOs.Boards;

public class BoardDetailsDto
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string BackgroundColor { get; set; }

    public string? Description { get; set; }

    public bool IsReadOnly { get; set; }

    public bool IsArchived { get; set; }

    public SubscriptionType? OwnerSubscriptionType { get; set; }

    public required UserSummaryDto Owner { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<ColumnSummaryDto> Columns { get; set; } = [];

    public required BoardMemberStatisticsDto MemberStatistics { get; set; }
}
