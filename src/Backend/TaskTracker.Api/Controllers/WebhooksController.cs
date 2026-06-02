using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Threading.Tasks;
using TaskTracker.Application.Features.Subscriptions.Commands.ProcessStripeWebhook;

namespace TaskTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController : ControllerBase
{
    private readonly IMediator _mediator;

    public WebhooksController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("stripe")]
    public async Task<IActionResult> ProcessStripeWebhookAsync()
    {
        using var streamReader = new StreamReader(HttpContext.Request.Body);
        var json = await streamReader.ReadToEndAsync();

        var signature = Request.Headers["Stripe-Signature"].ToString();

        var command = new ProcessStripeWebhookCommand
        {
            JsonPayload = json,
            Signature = signature
        };

        var result = await _mediator.Send(command);

        return result.IsSuccess
            ? Ok()
            : BadRequest(result.ErrorMessage);
    }
}
