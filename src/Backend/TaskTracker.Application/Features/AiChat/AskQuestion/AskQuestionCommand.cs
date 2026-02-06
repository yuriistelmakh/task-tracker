using MediatR;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Application.Features.AiChat.AskQuestion;

public class AskQuestionCommand : IRequest<Result<AiChatMessageDto>>
{
    public int UserId { get; set; }

    public required string Question { get; set; }
}
