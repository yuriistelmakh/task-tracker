using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using MudBlazor;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.WebApp.Components.Pages.Subscription;

public partial class SubscriptionSuccess : IDisposable
{
    [Inject]
    public NavigationManager Nav { get; private set; } = default!;

    [Inject]
    public IAuthService AuthService { get; private set; } = default!;

    [Inject]
    public ISnackbar Snackbar { get; private set; } = default!;

    private string _planName = "Premium";
    private int _countdown = 5;
    private bool _isRefreshing = true;
    private System.Threading.Timer? _timer;

    protected override async Task OnInitializedAsync()
    {
        var uri = Nav.ToAbsoluteUri(Nav.Uri);
        var queryParams = QueryHelpers.ParseQuery(uri.Query);

        if (queryParams.TryGetValue("plan", out var plan))
        {
            _planName = plan.ToString();
        }

        await RefreshAuthentication();

        StartCountdown();
    }

    private async Task RefreshAuthentication()
    {
        try
        {
            await Task.Delay(500);

            var refreshSuccess = await AuthService.RefreshTokenAsync();

            if (refreshSuccess)
            {
                Snackbar.Add("Subscription applied successfully!", Severity.Success);
            }
            else
            {
                Snackbar.Add("Could not refresh authentication. Please log in again.", Severity.Warning);
            }

            _isRefreshing = false;
            StateHasChanged();
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to refresh authentication: {ex.Message}", Severity.Warning);
            _isRefreshing = false;
            StateHasChanged();
        }
    }

    private void StartCountdown()
    {
        _timer = new System.Threading.Timer(async _ =>
        {
            _countdown--;
            
            if (_countdown <= 0)
            {
                await InvokeAsync(() =>
                {
                    Nav.NavigateTo("/");
                });
            }
            else
            {
                await InvokeAsync(StateHasChanged);
            }
        }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    private void GoToHome()
    {
        Nav.NavigateTo("/");
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
