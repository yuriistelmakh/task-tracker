using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;
using MudBlazor;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.WebApp.Components.Pages.VideoCall;

public partial class VideoCall : IAsyncDisposable
{
    [Parameter]
    public int BoardId { get; set; }

    [Inject]
    public IJSRuntime JS { get; private set; } = default!;

    [Inject]
    public ICurrentUserService CurrentUserService { get; private set; } = default!;

    [Inject]
    public ISnackbar Snackbar { get; private set; } = default!;

    [Inject]
    public IConfiguration Configuration { get; private set; } = default!;

    [Inject]
    public NavigationManager Nav { get; private set; } = default!;

    [Inject]
    public IUsersService UsersService { get; private set; } = default!;

    private int _currentUserId;
    private DotNetObjectReference<VideoCall>? _dotNetHelper;
    private List<RemoteParticipant> _remoteParticipants = new();
    private int? _pinnedParticipantId = null;
    private bool _isScreenSharing = false;
    private const int ScreenShareUserId = -1;

    private bool isVideoEnabled = true;
    private bool isAudioEnabled = true;

    private List<MediaDeviceInfo> _audioInputDevices = new();
    private List<MediaDeviceInfo> _videoDevices = new();
    private string? _selectedAudioDeviceId;
    private string? _selectedVideoDeviceId;
    private bool _showDeviceSettings = false;
    private bool _showParticipantsList = false;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var uri = Nav.ToAbsoluteUri(Nav.Uri);
            var queryParams = QueryHelpers.ParseQuery(uri.Query);

            if (queryParams.TryGetValue("video", out var videoValue))
            {
                isVideoEnabled = videoValue.ToString().Equals("true", StringComparison.OrdinalIgnoreCase);
            }

            if (queryParams.TryGetValue("audio", out var audioValue))
            {
                isAudioEnabled = audioValue.ToString().Equals("true", StringComparison.OrdinalIgnoreCase);
            }

            var userId = await CurrentUserService.GetUserId();

            if (userId is null)
            {
                Snackbar.Add("User is not authenticated", Severity.Error);
                return;
            }

            _currentUserId = userId.Value;

            var baseUrl = Configuration["ApiSettings:BaseUrl"];
            var hubPath = Configuration["ApiSettings:VideoChatHubPath"];
            var hubUrl = $"{baseUrl?.TrimEnd('/')}{hubPath}";

            _dotNetHelper = DotNetObjectReference.Create(this);

            await JS.InvokeVoidAsync("webRtcInterop.init",
                BoardId,
                userId.Value,
                isAudioEnabled,
                isVideoEnabled,
                hubUrl,
                _dotNetHelper);

            if (!isVideoEnabled)
            {
                await JS.InvokeVoidAsync("webRtcInterop.toggleVideo");
            }

                    if (!isAudioEnabled)
                    {
                        await JS.InvokeVoidAsync("webRtcInterop.toggleAudio");
                    }

                    await LoadAvailableDevices();
                }
            }

    [JSInvokable]
    public async Task OnExistingParticipantsLoaded(int userId)
    {
        if (userId == _currentUserId)
        {
            return;
        }

        if (_remoteParticipants.Any(p => p.UserId == userId))
        {
            return;
        }

        var userResult = await UsersService.GetByIdAsync(userId);

        var userName = userResult.IsSuccess && userResult.Value is not null
            ? userResult.Value.DisplayName
            : $"User {userId}";

        _remoteParticipants.Add(new RemoteParticipant
        {
            UserId = userId,
            DisplayName = userName
        });

        await InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public async Task OnUserJoined(int userId)
    {
        if (userId == _currentUserId)
        {
            return;
        }

        if (_remoteParticipants.Any(p => p.UserId == userId))
        {
            return;
        }

        var userResult = await UsersService.GetByIdAsync(userId);

        var userName = userResult.IsSuccess && userResult.Value is not null
            ? userResult.Value.DisplayName
            : $"User {userId}";

        _remoteParticipants.Add(new RemoteParticipant
        {
            UserId = userId,
            DisplayName = userName
        });

        Snackbar.Add($"{userName} joined the call", Severity.Success);

        await InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public async Task OnUserLeft(int userId)
    {
        var participant = _remoteParticipants.FirstOrDefault(p => p.UserId == userId);
        if (participant is not null)
        {
            _remoteParticipants.Remove(participant);
            Snackbar.Add($"{participant.DisplayName} left the call", Severity.Info);
        }

        await InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public async Task CreateRemoteVideoElement(int userId)
    {
        await InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public async Task OnScreenShareStopped()
    {
        _isScreenSharing = false;

        if (_pinnedParticipantId == ScreenShareUserId)
        {
            _pinnedParticipantId = null;
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task ToggleCamera()
    {
        isVideoEnabled = await JS.InvokeAsync<bool>("webRtcInterop.toggleVideo");
    }

    private async Task ToggleMic()
    {
        isAudioEnabled = await JS.InvokeAsync<bool>("webRtcInterop.toggleAudio");
    }

    private async Task ToggleScreenShare()
    {
        try
        {
            _isScreenSharing = await JS.InvokeAsync<bool>("webRtcInterop.toggleScreenShare");

            if (_isScreenSharing)
            {
                Snackbar.Add("Screen sharing started", Severity.Success);
            }
            else
            {
                Snackbar.Add("Screen sharing stopped", Severity.Info);
                if (_pinnedParticipantId == ScreenShareUserId)
                {
                    _pinnedParticipantId = null;
                }
            }

            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to toggle screen share: {ex.Message}", Severity.Error);
        }
    }

    private async Task LoadAvailableDevices()
    {
        try
        {
            var devices = await JS.InvokeAsync<MediaDeviceInfo[]>("webRtcInterop.getAvailableDevices");

            _audioInputDevices = devices.Where(d => d.Kind == "audioinput").ToList();
            _videoDevices = devices.Where(d => d.Kind == "videoinput").ToList();

            var currentDevices = await JS.InvokeAsync<CurrentDevices>("webRtcInterop.getCurrentDevices");
            _selectedAudioDeviceId = currentDevices.AudioDeviceId;
            _selectedVideoDeviceId = currentDevices.VideoDeviceId;

            await InvokeAsync(StateHasChanged);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to load devices: {ex.Message}", Severity.Warning);
        }
    }

    private async Task ChangeAudioDevice(string deviceId)
    {
        try
        {
            await JS.InvokeVoidAsync("webRtcInterop.changeAudioDevice", deviceId);
            _selectedAudioDeviceId = deviceId;
            Snackbar.Add("Audio device changed", Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to change audio device: {ex.Message}", Severity.Error);
        }
    }

    private async Task ChangeVideoDevice(string deviceId)
    {
        try
        {
            await JS.InvokeVoidAsync("webRtcInterop.changeVideoDevice", deviceId);
            _selectedVideoDeviceId = deviceId;
            Snackbar.Add("Video device changed", Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to change video device: {ex.Message}", Severity.Error);
        }
    }

    private void ToggleDeviceSettings()
    {
        _showDeviceSettings = !_showDeviceSettings;
    }

    private void ToggleParticipantsList()
    {
        _showParticipantsList = !_showParticipantsList;
    }

    private int GetTotalParticipants()
    {
        return _remoteParticipants.Count + 1;
    }

    private async Task LeaveCall()
    {
        await JS.InvokeVoidAsync("webRtcInterop.leaveCall", _currentUserId);

        Nav.NavigateTo($"/boards/{BoardId}");
    }

    private void PinParticipant(int userId)
    {
        _pinnedParticipantId = userId;
        StateHasChanged();
    }

    private void UnpinParticipant()
    {
        _pinnedParticipantId = null;
        StateHasChanged();
    }

    private void PinLocalVideo()
    {
        _pinnedParticipantId = _currentUserId;
        StateHasChanged();
    }

    private void PinScreenShare()
    {
        _pinnedParticipantId = ScreenShareUserId;
        StateHasChanged();
    }

    private bool IsParticipantPinned(int userId)
    {
        return _pinnedParticipantId == userId;
    }

    private bool IsLocalVideoPinned()
    {
        return _pinnedParticipantId == _currentUserId;
    }

    private bool IsScreenSharePinned()
    {
        return _pinnedParticipantId == ScreenShareUserId;
    }

    public async ValueTask DisposeAsync()
    {
        await JS.InvokeVoidAsync("webRtcInterop.leaveCall", _currentUserId);
        _dotNetHelper?.Dispose();
    }

        private class RemoteParticipant
        {
            public int UserId { get; set; }
            public string DisplayName { get; set; } = string.Empty;
        }

        private class MediaDeviceInfo
        {
            public string DeviceId { get; set; } = string.Empty;
            public string Kind { get; set; } = string.Empty;
            public string Label { get; set; } = string.Empty;
        }

        private class CurrentDevices
        {
            public string? AudioDeviceId { get; set; }
            public string? VideoDeviceId { get; set; }
        }
    }
