using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor;
using System.Threading.Tasks;
using TaskTracker.Domain.DTOs.AiChat;
using TaskTracker.Services.Abstraction.Interfaces.Services;
using TaskTracker.WebApp.Models;

namespace TaskTracker.WebApp.Components.Shared;

public partial class AiChatSidebar : IAsyncDisposable
{
    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Inject]
    public IAiChatService AiChatService { get; private set; } = default!;

    [Inject]
    public IJSRuntime JS { get; set; } = default!;

    private List<AiChatMessageModel> Messages { get; set; } = [];

    private string? _newMessage { get; set; } = string.Empty;
    private ElementReference _messagesContainer;
    private ElementReference _scrollAnchor;
    private MudTextField<string> _textFieldRef = default!;
    private bool _isLoading = false;

    private async Task Close()
    {
        await OnClose.InvokeAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender && Messages.Any())
        {
            await ScrollToBottom();
        }
    }

    private async Task SendMessage()
    {
        if (string.IsNullOrWhiteSpace(_newMessage) || _isLoading)
        {
            return;
        }

        var messageText = _newMessage;
        _newMessage = string.Empty;

        var message = new AiChatMessageModel
        {
            Content = messageText,
            CreatedAt = DateTime.Now,
            IsUserMessage = true
        };

        Messages.Add(message);
        _isLoading = true;
        StateHasChanged();

        await ScrollToBottom();

        var result = await AiChatService.AskAsync(messageText);
        _isLoading = false;

        if (result.IsSuccess)
        {
            Messages.Add(new AiChatMessageModel
            {
                Content = result.Value.Content,
                CreatedAt = result.Value.CreatedAt,
                IsUserMessage = false
            });
        }
        else
        {
            Messages.Add(new AiChatMessageModel
            {
                Content = "Error: " + result.ErrorMessage,
                CreatedAt = DateTime.Now,
                IsUserMessage = false
            });
        }

        StateHasChanged();
        await ScrollToBottom();
    }

    private async Task ScrollToBottom()
    {
        await JS.InvokeVoidAsync("scrollToElement", _scrollAnchor);
    }

    public async ValueTask DisposeAsync()
    {
        await Task.CompletedTask;
    }
}
