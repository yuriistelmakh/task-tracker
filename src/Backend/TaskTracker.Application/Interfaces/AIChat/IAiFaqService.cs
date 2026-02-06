using System.Collections.Generic;
using System.Threading.Tasks;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Application.Interfaces.AIChat;

public interface IAiFaqService
{
    Task SeedFaqTestDataAsync();
    Task<string> AskAsync(int userId, string question);
    Task<List<AiChatMessageDto>> GetChatHistoryAsync(int userId);
}
