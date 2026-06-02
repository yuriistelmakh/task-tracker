using MediatR;
using TaskTracker.Domain.DTOs.Subscriptions;

namespace TaskTracker.Application.Features.Subscriptions.Queries.GetSubscriptionDetails;

public class GetSubscriptionDetailsQuery : IRequest<SubscriptionDetailsDto?>
{
    public int UserId { get; set; }

    public GetSubscriptionDetailsQuery(int userId)
    {
        UserId = userId;
    }
}
