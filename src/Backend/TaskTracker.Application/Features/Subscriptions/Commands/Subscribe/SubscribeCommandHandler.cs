using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Subscriptions;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Features.Subscriptions.Commands.Subscribe;

public class SubscribeCommandHandler : IRequestHandler<SubscribeCommand, Result<string>>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly ISubscriptionService _subscriptionService;

    public SubscribeCommandHandler(IUnitOfWorkFactory unitOfWorkFactory, ISubscriptionService subscriptionService)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _subscriptionService = subscriptionService;
    }

    public async Task<Result<string>> Handle(SubscribeCommand request, CancellationToken cancellationToken)
    {
        using var uow = _unitOfWorkFactory.Create();

        var user = await uow.UserRepository.GetAsync(request.UserId);

        if (user is null)
        {
            return Result<string>.NotFound($"User with id {request.UserId} not found");
        }

        var subscriptionType = await uow.SubscriptionTypeRepository.GetAsync(request.SubscriptionTypeId);

        if (subscriptionType is null)
        {
            return Result<string>.NotFound($"Subscription type with id {request.SubscriptionTypeId} not found");
        }

        var existingSubscription = await uow.SubscriptionRepository.GetByUserIdAsync(request.UserId);

        //if (existingSubscription != null && existingSubscription.Status == Domain.Enums.SubscriptionStatus.Active)
        //{
        //    return Result<string>.Failure("User already has an active subscription");
        //}

        var url = await _subscriptionService.CreateCheckoutSessionAsync(request.UserId, request.SubscriptionTypeId, user, subscriptionType);

        return Result<string>.Success(url);
    }
}
