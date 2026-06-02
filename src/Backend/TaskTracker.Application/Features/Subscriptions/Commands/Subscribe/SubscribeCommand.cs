using MediatR;

namespace TaskTracker.Application.Features.Subscriptions.Commands.Subscribe;

public class SubscribeCommand : IRequest<Result<string>>
{
    public int UserId { get; set; }

    public int SubscriptionTypeId { get; set; }
}
