using MediatR;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.AIChat;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Application.Features.AiChat.GetChatHistory;

public class GetChatHistoryQueryHandler : IRequestHandler<GetChatHistoryQuery, Result<List<AiChatMessageDto>>>
{
    private readonly IAiFaqService _aiFaqService;

    public GetChatHistoryQueryHandler(IAiFaqService aiFaqService)
    {
        _aiFaqService = aiFaqService;
    }

    public async Task<Result<List<AiChatMessageDto>>> Handle(GetChatHistoryQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var history = await _aiFaqService.GetChatHistoryAsync(request.UserId);
            return Result<List<AiChatMessageDto>>.Success(history);
        }
        catch (Exception ex)
        {
            return Result<List<AiChatMessageDto>>.Failure($"Failed to retrieve chat history: {ex.Message}");
        }
    }
}
