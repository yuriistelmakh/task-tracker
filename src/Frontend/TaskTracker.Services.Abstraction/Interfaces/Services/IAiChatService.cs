using TaskTracker.Domain;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Services.Abstraction.Interfaces.Services;

public interface IAiChatService
{
    Task<Result<AiChatMessageDto>> AskAsync(int userId, string question);
    Task<Result<IEnumerable<AiChatMessageDto>>> GetHistoryAsync(int userId);
}
