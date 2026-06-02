using MediatR;

namespace TaskTracker.Application.Features.Subscriptions.Commands.ProcessStripeWebhook;

public class ProcessStripeWebhookCommand : IRequest<Result>
{
    public required string JsonPayload { get; set; }

    public required string Signature { get; set; }
}
