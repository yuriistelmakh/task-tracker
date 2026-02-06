using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.AIChat;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Application.Features.AiChat.AskQuestion;

public class AskQuestionCommandHandler : IRequestHandler<AskQuestionCommand, Result<AiChatMessageDto>>
{
    private readonly IAiFaqService _aiService;

    public AskQuestionCommandHandler(IAiFaqService aiService)
    {
        _aiService = aiService;
    }

    public async Task<Result<AiChatMessageDto>> Handle(AskQuestionCommand request, CancellationToken cancellationToken)
    {
        var answer = await _aiService.AskAsync(request.UserId, request.Question);

        var answerDto = new AiChatMessageDto
        {
            Content = answer,
            CreatedAt = DateTime.UtcNow,
            IsUserMessage = false
        };

        return Result<AiChatMessageDto>.Success(answerDto);
    }
}
