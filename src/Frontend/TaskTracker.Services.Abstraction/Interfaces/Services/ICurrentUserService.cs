using TaskTracker.Domain.Enums;

namespace TaskTracker.Services.Abstraction.Interfaces.Services;

public interface ICurrentUserService
{
    Task<string?> GetUserDisplayName();
    Task<bool> IsUserAuthenticated();
    Task<int?> GetUserId();
    Task<SubscriptionType> GetSubscriptionTypeAsync();
    Task<SubscriptionStatus> GetSubscriptionStatusAsync();
}
