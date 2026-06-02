using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Subscriptions;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Features.Subscriptions.Commands.CancelSubscription;

public class CancelSubscriptionCommandHandler : IRequestHandler<CancelSubscriptionCommand, Result>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly ISubscriptionService _subscriptionService;

    public CancelSubscriptionCommandHandler(IUnitOfWorkFactory unitOfWorkFactory, ISubscriptionService subscriptionService)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _subscriptionService = subscriptionService;
    }

    public async Task<Result> Handle(CancelSubscriptionCommand request, CancellationToken cancellationToken)
    {
        using var uow = _unitOfWorkFactory.Create();

        var subscription = await uow.SubscriptionRepository.GetByUserIdAsync(request.UserId);

        if (subscription is null)
        {
            return Result.NotFound($"Active subscription for user {request.UserId} not found");
        }

        if (subscription.Status != SubscriptionStatus.Active)
        {
            return Result.Failure("Subscription is not active");
        }

        if (string.IsNullOrWhiteSpace(subscription.StripeSubscriptionId))
        {
            return Result.Failure("Stripe subscription ID is missing");
        }

        await _subscriptionService.CancelSubscriptionAsync(subscription.StripeSubscriptionId);

        subscription.Status = SubscriptionStatus.Cancelled;
        await uow.SubscriptionRepository.UpdateAsync(subscription);

        uow.Commit();

        return Result.Success();
    }
}
