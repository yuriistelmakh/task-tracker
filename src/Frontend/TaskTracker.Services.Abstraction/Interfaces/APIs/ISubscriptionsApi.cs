using Refit;
using TaskTracker.Domain.DTOs.Subscriptions;

namespace TaskTracker.Services.Abstraction.Interfaces.APIs;

public interface ISubscriptionsApi
{
    [Get("/api/subscriptions/{userId}")]
    public Task<IApiResponse<SubscriptionDetailsDto>> GetDetailsAsync(int userId);

    [Post("/api/subscriptions/subscribe")]
    public Task<IApiResponse<string>> SubscribeAsync(int userId, int subscriptionTypeId);

    [Post("/api/subscriptions/cancel")]
    public Task<IApiResponse> CancelAsync(int userId);

    [Post("/api/subscriptions/reactivate")]
    public Task<IApiResponse> ReactivateAsync(int userId);
}
