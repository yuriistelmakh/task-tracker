using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Subscriptions;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Features.Subscriptions.Commands.ReactivateSubscription;

public class ReactivateSubscriptionCommandHandler : IRequestHandler<ReactivateSubscriptionCommand, Result>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly ISubscriptionService _subscriptionService;

    public ReactivateSubscriptionCommandHandler(IUnitOfWorkFactory unitOfWorkFactory, ISubscriptionService subscriptionService)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _subscriptionService = subscriptionService;
    }

    public async Task<Result> Handle(ReactivateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        using var uow = _unitOfWorkFactory.Create();

        var subscription = await uow.SubscriptionRepository.GetByUserIdAsync(request.UserId);

        if (subscription is null)
        {
            return Result.NotFound($"Subscription for user {request.UserId} not found");
        }

        if (subscription.Status != SubscriptionStatus.Cancelled)
        {
            return Result.Failure("Only cancelled subscriptions can be reactivated");
        }

        if (string.IsNullOrWhiteSpace(subscription.StripeSubscriptionId))
        {
            return Result.Failure("Stripe subscription ID is missing");
        }

        await _subscriptionService.ReactivateSubscriptionAsync(subscription.StripeSubscriptionId);

        subscription.Status = SubscriptionStatus.Active;
        await uow.SubscriptionRepository.UpdateAsync(subscription);

        uow.Commit();

        return Result.Success();
    }
}
