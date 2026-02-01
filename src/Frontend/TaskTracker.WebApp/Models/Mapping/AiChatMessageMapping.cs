using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.WebApp.Models.Mapping;

public static class AiChatMessageMapping
{
    public static AiChatMessageModel ToModel(this AiChatMessageDto dto)
    {
        return new AiChatMessageModel
        {
            Content = dto.Content,
            CreatedAt = dto.CreatedAt,
            IsUserMessage = dto.IsUserMessage
        };
    }
}
