using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using TaskTracker.Application.Features.AiChat.AskQuestion;
using TaskTracker.Application.Interfaces.AIChat;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AiChatController : ControllerBase
{
    private readonly IMediator _mediator;

    public AiChatController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("ask")]
    public async Task<IActionResult> AskAsync([FromBody] AiChatMessageDto message)
    {
        var command = new AskQuestionCommand
        {
            Question = message.Content
        };

        var result = await _mediator.Send(command);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.ErrorMessage);
    }
}
