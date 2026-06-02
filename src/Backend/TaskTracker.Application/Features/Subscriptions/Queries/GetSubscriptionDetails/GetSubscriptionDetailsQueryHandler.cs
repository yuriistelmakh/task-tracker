using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.DTOs.Subscriptions;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Features.Subscriptions.Queries.GetSubscriptionDetails;

public class GetSubscriptionDetailsQueryHandler : IRequestHandler<GetSubscriptionDetailsQuery, SubscriptionDetailsDto?>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public GetSubscriptionDetailsQueryHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<SubscriptionDetailsDto?> Handle(GetSubscriptionDetailsQuery request, CancellationToken cancellationToken)
    {
        using var uow = _unitOfWorkFactory.Create();

        var subscription = await uow.SubscriptionRepository.GetByUserIdAsync(request.UserId);

        uow.Commit();

        if (subscription is null)
        {
            return new SubscriptionDetailsDto
            {
                Type = SubscriptionType.Free,
                Status = SubscriptionStatus.Active,
                CurrentPeriodEnd = null
            };
        }

        return new SubscriptionDetailsDto
        {
            Type = (SubscriptionType)subscription.SubscriptionTypeId,
            Status = subscription.Status,
            CurrentPeriodEnd = subscription.CurrentPeriodEnd
        };
    }
}
