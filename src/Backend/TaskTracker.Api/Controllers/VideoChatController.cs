using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using TaskTracker.Application.Features.VideoChat.Queries.GetActiveCallInfo;

namespace TaskTracker.Api.Controllers;

[ApiController]
[Route("api/boards/{boardId}/videochat")]
[Authorize]
public class VideoChatController : ControllerBase
{
    private readonly IMediator _mediator;

    public VideoChatController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("info")]
    public async Task<IActionResult> GetActiveCallInfo([FromRoute] int boardId)
    {
        var query = new GetActiveCallInfoQuery { BoardId = boardId };
        var result = await _mediator.Send(query);

        return Ok(result);
    }
}