namespace TaskTracker.WebApp.Models;

public class AiChatMessageModel
{
    public required string Content { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsUserMessage { get; set; }
}
