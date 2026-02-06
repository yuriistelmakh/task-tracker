using Refit;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Services.Abstraction.Interfaces.APIs;

public interface IAiChatApi
{
    [Post("/api/aichat/ask")]
    public Task<IApiResponse<AiChatMessageDto>> AskAsync([Body] AiChatMessageDto question);

    [Get("/api/aichat/history/{userId}")]
    public Task<IApiResponse<IEnumerable<AiChatMessageDto>>> GetHistoryAsync(int userId);
}
