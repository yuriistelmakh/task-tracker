using MediatR;
using System.Collections.Generic;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Application.Features.AiChat.GetChatHistory;

public class GetChatHistoryQuery : IRequest<Result<List<AiChatMessageDto>>>
{
    public int UserId { get; set; }
}
