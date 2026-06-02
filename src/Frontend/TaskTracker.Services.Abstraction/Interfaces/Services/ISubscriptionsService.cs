using TaskTracker.Domain;
using TaskTracker.Domain.DTOs.Subscriptions;

namespace TaskTracker.Services.Abstraction.Interfaces.Services;

public interface ISubscriptionsService
{
    public Task<Result<SubscriptionDetailsDto>> GetDetailsAsync(int userId);

    public Task<Result<string>> SubscribeAsync(int userId, int subscriptionTypeId);

    public Task<Result> CancelAsync(int userId);

    public Task<Result> ReactivateAsync(int userId);
}
