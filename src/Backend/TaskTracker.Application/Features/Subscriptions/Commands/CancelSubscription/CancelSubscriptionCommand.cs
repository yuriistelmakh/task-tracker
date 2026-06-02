using MediatR;

namespace TaskTracker.Application.Features.Subscriptions.Commands.CancelSubscription;

public class CancelSubscriptionCommand : IRequest<Result>
{
    public int UserId { get; set; }
}
