namespace TaskTracker.Domain.DTOs.Boards;

public class ArchivedBoardDto
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public required string BackgroundColor { get; set; }
}
