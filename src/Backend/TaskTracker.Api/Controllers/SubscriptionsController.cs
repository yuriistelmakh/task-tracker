using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using TaskTracker.Application.Features.Subscriptions.Commands;
using TaskTracker.Application.Features.Subscriptions.Commands.CancelSubscription;
using TaskTracker.Application.Features.Subscriptions.Commands.ReactivateSubscription;
using TaskTracker.Application.Features.Subscriptions.Commands.Subscribe;
using TaskTracker.Application.Features.Subscriptions.Queries.GetSubscriptionDetails;

namespace TaskTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SubscriptionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("subscribe")]
    public async Task<IActionResult> SubscribeAsync(int userId, int subscriptionTypeId)
    {
        var command = new SubscribeCommand
        {
            UserId = userId,
            SubscriptionTypeId = subscriptionTypeId
        };

        var result = await _mediator.Send(command);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.ErrorMessage);
    }

        [HttpPost("cancel")]
        public async Task<IActionResult> Cancel([FromQuery] int userId)
        {
            var command = new CancelSubscriptionCommand { UserId = userId };

            var result = await _mediator.Send(command);

            return result.IsSuccess
                ? Ok()
                : BadRequest(result.ErrorMessage);
        }

        [HttpPost("reactivate")]
        public async Task<IActionResult> ReactivateAsync([FromQuery] int userId)
        {
            var command = new ReactivateSubscriptionCommand { UserId = userId };

            var result = await _mediator.Send(command);

                        return result.IsSuccess
                            ? Ok()
                            : BadRequest(result.ErrorMessage);
                    }

                [HttpGet("{userId}")]
                public async Task<IActionResult> GetDetails(int userId)
                {
                    var query = new GetSubscriptionDetailsQuery(userId);

                    var result = await _mediator.Send(query);

                    return Ok(result);
                }
            }
