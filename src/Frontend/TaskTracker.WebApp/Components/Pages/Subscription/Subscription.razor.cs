using Microsoft.AspNetCore.Components;
using Microsoft.VisualBasic;
using MudBlazor;
using TaskTracker.Domain.Enums;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.WebApp.Components.Pages.Subscription;

public partial class Subscription
{
    [Inject]
    public ISnackbar Snackbar { get; private set; } = default!;

    [Inject]
    public ICurrentUserService CurrentUserService { get; private set; } = default!;

    [Inject]
    public ISubscriptionsService SubscriptionsService { get; private set; } = default!;

    [Inject]
    public NavigationManager Nav { get; private set; } = default!;

    private SubscriptionType _currentSubscription;
    private int? _loadingPlanId = null;
    private int? _userId;

    protected override async Task OnInitializedAsync()
    {
        _currentSubscription = await CurrentUserService.GetSubscriptionTypeAsync();
        _userId = await CurrentUserService.GetUserId();
    }

    private bool IsCurrentPlan(int subsciptionTypeId)
    {
        return (int)_currentSubscription == subsciptionTypeId;
    }

    private bool IsLoading(int planId) => _loadingPlanId == planId;

    private void OnDowngradeToFree()
    {
        if (_userId is not null)
        {
            Nav.NavigateTo($"/profile/{_userId}?tab=3&action=cancel");
        }
    }

    private async Task OnSubscribe(int subscriptionTypenId)
    {
        _loadingPlanId = subscriptionTypenId;
        StateHasChanged();

        var userId = _userId;

        if (userId is null)
        {
            _loadingPlanId = null;
            StateHasChanged();
            Snackbar.Add("User unauthenticated", Severity.Error);
            return;
        }

        var result = await SubscriptionsService.SubscribeAsync(userId.Value, subscriptionTypenId);

        if (!result.IsSuccess)
        {
            _loadingPlanId = null;
            StateHasChanged();
            Snackbar.Add($"Failed to subscribe: {result.ErrorMessage}", Severity.Error);
            return;
        }

        Nav.NavigateTo(result.Value!);
    }
}
