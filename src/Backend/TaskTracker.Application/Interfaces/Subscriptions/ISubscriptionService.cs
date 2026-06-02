using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Interfaces.Subscriptions;

public interface ISubscriptionService
{
    Task<string> CreateCheckoutSessionAsync(int userId, int subscriptionTypeId, User user, SubscriptionType type);
    Task ProcessPaymentEventAsync(string payload, string signature);
    Task CancelSubscriptionAsync(string stripeSubscriptionId);
    Task ReactivateSubscriptionAsync(string stripeSubscriptionId);
}
