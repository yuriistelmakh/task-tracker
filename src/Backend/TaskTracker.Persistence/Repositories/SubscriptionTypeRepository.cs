using System.Data;
using TaskTracker.Application.Interfaces.Repositories;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Persistence.Repositories;

public class SubscriptionTypeRepository : Repository<SubscriptionType, int>, ISubscriptionTypeRepository
{
    public SubscriptionTypeRepository(IDbTransaction transaction) : base(transaction)
    {
    }
}
