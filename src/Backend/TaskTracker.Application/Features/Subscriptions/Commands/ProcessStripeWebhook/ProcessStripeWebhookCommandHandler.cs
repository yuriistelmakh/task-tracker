using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Subscriptions;
using TaskTracker.Application.Interfaces.UoW;

namespace TaskTracker.Application.Features.Subscriptions.Commands.ProcessStripeWebhook;

public class ProcessStripeWebhookCommandHandler : IRequestHandler<ProcessStripeWebhookCommand, Result>
{
    private readonly ISubscriptionService _subscriptionService;

    public ProcessStripeWebhookCommandHandler(ISubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }

    public async Task<Result> Handle(ProcessStripeWebhookCommand request, CancellationToken cancellationToken)
    {
        await _subscriptionService.ProcessPaymentEventAsync(request.JsonPayload, request.Signature);

        return Result.Success();
    }
}
