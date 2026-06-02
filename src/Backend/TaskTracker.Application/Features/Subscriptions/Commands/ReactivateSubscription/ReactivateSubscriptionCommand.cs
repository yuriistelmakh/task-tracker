using MediatR;

namespace TaskTracker.Application.Features.Subscriptions.Commands.ReactivateSubscription;

public class ReactivateSubscriptionCommand : IRequest<Result>
{
    public int UserId { get; set; }
}
