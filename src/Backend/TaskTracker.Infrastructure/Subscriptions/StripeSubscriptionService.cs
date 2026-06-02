using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Subscriptions;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Infrastructure.Subscriptions;

public class StripeSubscriptionService : ISubscriptionService
{
    private readonly IConfiguration _configuration;
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public StripeSubscriptionService(IConfiguration configuration, IUnitOfWorkFactory unitOfWorkFactory)
    {
        _configuration = configuration;
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<string> CreateCheckoutSessionAsync(int userId, int subscriptionTypeId, TaskTracker.Domain.Entities.User user, TaskTracker.Domain.Entities.SubscriptionType type)
    {
        if (string.IsNullOrWhiteSpace(type.PriceId))
        {
            throw new InvalidOperationException($"SubscriptionType '{type.Name}' does not have a valid PriceId configured.");
        }

        var sessionOptions = new SessionCreateOptions
        {
            Mode = "subscription",
            LineItems = new List<SessionLineItemOptions>
            {
                new SessionLineItemOptions
                {
                    Price = type.PriceId,
                    Quantity = 1
                }
            },
            Metadata = new Dictionary<string, string>
            {
                { "UserId", userId.ToString() },
                { "SubscriptionTypeId", subscriptionTypeId.ToString() },
                { "UserEmail", user.Email },
                { "UserDisplayName", user.DisplayName }
            },
            CustomerEmail = user.Email,
            SuccessUrl = "https://localhost:7289/subscription/success",
            CancelUrl = "https://localhost:7289/subscription/cancel",
        };

        var sessionService = new SessionService();

        var requestOptions = new RequestOptions
        {
            ApiKey = _configuration["Stripe:Secret"]
        };

        var session = await sessionService.CreateAsync(sessionOptions, requestOptions);

        return session.Url;
    }

    public async Task CancelSubscriptionAsync(string stripeSubscriptionId)
    {
        var subscriptionService = new SubscriptionService();

        var requestOptions = new RequestOptions
        {
            ApiKey = _configuration["Stripe:Secret"]
        };

        await subscriptionService.UpdateAsync(stripeSubscriptionId, new SubscriptionUpdateOptions
        {
            CancelAtPeriodEnd = true
        }, requestOptions);
    }

    public async Task ReactivateSubscriptionAsync(string stripeSubscriptionId)
    {
        var subscriptionService = new SubscriptionService();

        var requestOptions = new RequestOptions
        {
            ApiKey = _configuration["Stripe:Secret"]
        };

        await subscriptionService.UpdateAsync(stripeSubscriptionId, new SubscriptionUpdateOptions
        {
            CancelAtPeriodEnd = false
        }, requestOptions);
    }

    public async Task ProcessPaymentEventAsync(string payload, string signature)
    {
        var stripeEvent = EventUtility.ConstructEvent(
                payload,
                signature,
                _configuration["Stripe:WebhookSecret"]
            );

        if (stripeEvent.Type == "checkout.session.completed")
        {
            var session = stripeEvent.Data.Object as Session;

            if (session?.SubscriptionId != null && session.Metadata != null)
            {
                using var uow = _unitOfWorkFactory.Create();

                if (!int.TryParse(session.Metadata.GetValueOrDefault("UserId"), out var userId))
                {
                    return;
                }

                if (!int.TryParse(session.Metadata.GetValueOrDefault("SubscriptionTypeId"), out var subscriptionTypeId))
                {
                    return;
                }

                var existingSubscription = await uow.SubscriptionRepository.GetByUserIdAsync(userId);

                var subscription = new TaskTracker.Domain.Entities.Subscription
                {
                    UserId = userId,
                    SubscriptionTypeId = subscriptionTypeId,
                    StripeCustomerId = session.CustomerId ?? string.Empty,
                    StripeSubscriptionId = session.SubscriptionId,
                    Status = SubscriptionStatus.Active,
                    CurrentPeriodEnd = DateTime.UtcNow.AddMonths(1)
                };

                await uow.SubscriptionRepository.AddAsync(subscription);

                var boards = await uow.BoardRepository.GetUsersOwnBoardsAsync(userId);

                var readOnlyBoards = boards.Where(b => b.IsReadOnly).ToList();

                foreach (var board in readOnlyBoards)
                {
                    board.IsReadOnly = false;
                    await uow.BoardRepository.UpdateAsync(board);
                }

                uow.Commit();
            }
        }
        else if (stripeEvent.Type == "invoice.payment_failed")
        {
            var invoice = stripeEvent.Data.Object as Invoice;

            if (invoice?.CustomerId != null)
            {
                using var uow = _unitOfWorkFactory.Create();

                var subscription = await uow.SubscriptionRepository.GetByStripeCustomerIdAsync(invoice.CustomerId);

                if (subscription != null)
                {
                    subscription.Status = SubscriptionStatus.PastDue;
                    await uow.SubscriptionRepository.UpdateAsync(subscription);
                    uow.Commit();
                }
            }
        }
        else if (stripeEvent.Type == "customer.subscription.deleted")
        {
            var stripeSubscription = stripeEvent.Data.Object as Stripe.Subscription;

            if (stripeSubscription?.CustomerId != null)
            {
                using var uow = _unitOfWorkFactory.Create();

                TaskTracker.Domain.Entities.Subscription? subscription = await uow.SubscriptionRepository.GetByStripeCustomerIdAsync(stripeSubscription.CustomerId);

                if (subscription != null)
                {
                    subscription.Status = SubscriptionStatus.Disabled;
                    subscription.CurrentPeriodEnd = null;

                    await uow.SubscriptionRepository.UpdateAsync(subscription);

                    var boards = await uow.BoardRepository.GetUsersOwnBoardsAsync(subscription.UserId);

                    var boardsToMakeReadOnly = boards.OrderBy(b => b.CreatedAt).Skip(3);

                    foreach (var board in boardsToMakeReadOnly)
                    {
                        board.IsReadOnly = true;
                        await uow.BoardRepository.UpdateAsync(board);
                    }

                    uow.Commit();
                }
            }
        }
        else if (stripeEvent.Type == "invoice.paid")
        {
            var invoice = stripeEvent.Data.Object as Invoice;

            if (invoice?.CustomerId != null)
            {
                using var uow = _unitOfWorkFactory.Create();

                var subscription = await uow.SubscriptionRepository.GetByStripeCustomerIdAsync(invoice.CustomerId);

                if (subscription != null)
                {
                    subscription.Status = SubscriptionStatus.Active;

                    if (invoice.Lines?.Data != null && invoice.Lines.Data.Count > 0)
                    {
                        var period = invoice.Lines.Data[0].Period;

                        if (period?.End != null)
                        {
                            subscription.CurrentPeriodEnd = period.End;
                        }
                    }

                    await uow.SubscriptionRepository.UpdateAsync(subscription);
                    uow.Commit();
                }
            }
        }
    }
}
