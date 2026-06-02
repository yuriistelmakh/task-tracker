using TaskTracker.Domain;
using TaskTracker.Domain.DTOs.Subscriptions;
using TaskTracker.Services.Abstraction.Interfaces.APIs;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.Services;

public class SubscriptionsService : ISubscriptionsService
{
    private readonly ISubscriptionsApi _subscriptionsApi;

    public SubscriptionsService(ISubscriptionsApi subscriptionsService)
    {
        _subscriptionsApi = subscriptionsService;
    }

    public async Task<Result<SubscriptionDetailsDto>> GetDetailsAsync(int userId)
    {
        var result = await _subscriptionsApi.GetDetailsAsync(userId);

        return result.IsSuccessful && result.Content is not null
            ? Result<SubscriptionDetailsDto>.Success(result.Content)
            : Result<SubscriptionDetailsDto>.Failure(result.Error?.Message ?? "Failed to get subscription details");
    }

    public async Task<Result<string>> SubscribeAsync(int userId, int subscriptionTypeId)
    {
        var result = await _subscriptionsApi.SubscribeAsync(userId, subscriptionTypeId);

        return result.IsSuccessful
            ? Result<string>.Success(result.Content)
            : Result<string>.Failure(result.Error.Message!);
    }

    public async Task<Result> CancelAsync(int userId)
    {
        var result = await _subscriptionsApi.CancelAsync(userId);

        return result.IsSuccessful
            ? Result.Success()
            : Result.Failure(result.Error.Message!);
    }

    public async Task<Result> ReactivateAsync(int userId)
    {
        var result = await _subscriptionsApi.ReactivateAsync(userId);

        return result.IsSuccessful
            ? Result.Success()
            : Result.Failure(result.Error.Message!);
    }
}
