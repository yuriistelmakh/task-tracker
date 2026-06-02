using Dapper;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Repositories;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Persistence.Repositories;

public class SubscriptionRepository : Repository<Subscription, int>, ISubscriptionRepository
{
    public SubscriptionRepository(IDbTransaction transaction) : base(transaction)
    {
    }

    public async Task<Subscription?> GetByUserIdAsync(int userId)
    {
        var sql = @"
            SELECT *
            FROM Subscriptions
            WHERE UserId = @UserId AND Status != 3
            ORDER BY Id DESC";

        var subscriptions = await Connection.QueryAsync<Subscription>(sql, transaction: Transaction, param: new { UserId = userId });

        return subscriptions.FirstOrDefault();
    }

    public async Task<Subscription?> GetByStripeCustomerIdAsync(string stripeCustomerId)
    {
        var sql = @"
            SELECT *
            FROM Subscriptions
            WHERE StripeCustomerId = @StripeCustomerId";

        var subscriptions = await Connection.QueryAsync<Subscription>(sql, transaction: Transaction, param: new { StripeCustomerId = stripeCustomerId });

        return subscriptions.FirstOrDefault();
    }
}
