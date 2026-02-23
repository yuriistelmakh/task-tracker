using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using TaskTracker.Services.Abstraction.Interfaces.Services;
using TaskTracker.WebApp.Models;

namespace TaskTracker.WebApp.Components.Pages.VideoCall;

public partial class JoinCallDialog : IAsyncDisposable
{
    [Parameter]
    public required int BoardId { get; set; }

    [CascadingParameter]
    public IMudDialogInstance Dialog { get; set; } = default!;

    [Inject]
    public IJSRuntime JS { get; set; } = default!;

    [Inject]
    public IVideoChatService VideoChatService { get; set; } = default!;

    [Inject]
    public IUsersService UsersService { get; set; } = default!;

    [Inject]
    public ISnackbar Snackbar { get; set; } = default!;

    private IJSObjectReference? _previewModule;
    private bool isVideoEnabled = true;
    private bool isAudioEnabled = true;
    private bool isLoading = true;
    private bool hasActiveCall;
    private int activeParticipantsCount;
    private List<ActiveParticipant> _activeParticipants = new();
    private bool _previewStarted = false;

    protected override async Task OnInitializedAsync()
    {
        var result = await VideoChatService.GetActiveCallInfoAsync(BoardId);

        if (result.IsSuccess && result.Value is not null)
        {
            hasActiveCall = result.Value.HasActiveCall;
            activeParticipantsCount = result.Value.ParticipantsCount;

            if (hasActiveCall)
            {
                await LoadActiveParticipants();
            }
        }

        isLoading = false;
    }

    private async Task LoadActiveParticipants()
    {
        try
        {
            var participantsResult = await VideoChatService.GetParticipantsAsync(BoardId);

            if (participantsResult.IsSuccess && participantsResult.Value != null)
            {
                var participants = new List<ActiveParticipant>();

                foreach (var p in participantsResult.Value)
                {
                    var userResult = await UsersService.GetByIdAsync(p.UserId);
                    var displayName = userResult.IsSuccess && userResult.Value != null 
                        ? userResult.Value.DisplayName 
                        : $"User {p.UserId}";

                    participants.Add(new ActiveParticipant
                    {
                        UserId = p.UserId,
                        DisplayName = displayName,
                        IsCameraOn = p.IsCameraOn,
                        IsMicrophoneOn = p.IsMicrophoneOn
                    });
                }

                _activeParticipants = participants.OrderBy(p => p.DisplayName).ToList();
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to load participants: {ex.Message}", Severity.Warning);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_previewStarted && !isLoading && _previewModule == null)
        {
            _previewStarted = true;

            try
            {
                _previewModule = await JS.InvokeAsync<IJSObjectReference>(
                    "import", "./js/video-preview.js");

                await _previewModule.InvokeVoidAsync("startPreview", "previewVideo");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to start preview: {ex.Message}");
                _previewStarted = false;
            }
        }
    }

    private async Task ToggleVideo()
    {
        if (_previewModule is null) return;

        isVideoEnabled = await _previewModule.InvokeAsync<bool>("toggleVideoPreview");
    }

    private async Task ToggleAudio()
    {
        if (_previewModule is null) return;

        isAudioEnabled = await _previewModule.InvokeAsync<bool>("toggleAudioPreview");
    }

    private void OnJoinCall()
    {
        var result = new JoinCallDialogResult
        {
            IsVideoEnabled = isVideoEnabled,
            IsAudioEnabled = isAudioEnabled,
            IsJoiningExistingCall = hasActiveCall
        };

        Dialog.Close(DialogResult.Ok(result));
    }

    private void OnCancel()
    {
        Dialog.Close(DialogResult.Cancel());
    }

        public async ValueTask DisposeAsync()
        {
            if (_previewModule is not null)
            {
                await _previewModule.InvokeVoidAsync("stopPreview");
                await _previewModule.DisposeAsync();
            }
        }

        private class ActiveParticipant
        {
            public int UserId { get; set; }
            public string DisplayName { get; set; } = string.Empty;
            public bool IsCameraOn { get; set; }
            public bool IsMicrophoneOn { get; set; }
        }
    }
