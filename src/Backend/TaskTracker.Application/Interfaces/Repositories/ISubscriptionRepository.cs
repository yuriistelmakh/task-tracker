using System.Threading.Tasks;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Interfaces.Repositories;

public interface ISubscriptionRepository : IRepository<Subscription, int>
{
    Task<Subscription?> GetByUserIdAsync(int userId);
    Task<Subscription?> GetByStripeCustomerIdAsync(string stripeCustomerId);
}
