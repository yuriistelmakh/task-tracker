using System;

namespace TaskTracker.Domain.DTOs.AiChat;

public class AiChatMessageDto
{
    public int UserId { get; set; }

    public required string Content { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsUserMessage { get; set; }
}
