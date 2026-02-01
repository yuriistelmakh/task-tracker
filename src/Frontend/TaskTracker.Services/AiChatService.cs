using TaskTracker.Domain;
using TaskTracker.Domain.DTOs.AiChat;
using TaskTracker.Services.Abstraction.Interfaces.APIs;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.Services;

public class AiChatService : IAiChatService
{
    private readonly IAiChatApi _aiChatApi;

    public AiChatService(IAiChatApi aiChatApi)
    {
        _aiChatApi = aiChatApi;
    }

    public async Task<Result<AiChatMessageDto>> AskAsync(string question)
    {
        var dto = new AiChatMessageDto
        {
            Content = question,
            CreatedAt = DateTime.UtcNow,
            IsUserMessage = true
        };

        var result = await _aiChatApi.AskAsync(dto);

        return result.IsSuccessful
            ? Result<AiChatMessageDto>.Success(result.Content)
            : Result<AiChatMessageDto>.Failure(result.Error.Content!);
    }
}
