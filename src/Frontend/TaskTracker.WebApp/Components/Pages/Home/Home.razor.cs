using Microsoft.AspNetCore.Components;
using MudBlazor;
using System.Runtime.InteropServices;
using TaskTracker.Domain.Enums;
using TaskTracker.Services.Abstraction.Interfaces.Services;
using TaskTracker.WebApp.Components.Shared;
using TaskTracker.WebApp.Models;
using TaskTracker.WebApp.Models.Mapping;

namespace TaskTracker.WebApp.Components.Pages.Home;

public partial class Home
{
    [Inject]
    public IBoardsService BoardsService { private get; set; } = default!;

    [Inject]
    public ISnackbar Snackbar { private get; set; } = default!;

    [Inject]
    public NavigationManager Nav { private get; set; } = default!;

    [Inject]
    public ICurrentUserService CurrentUserService { private get; set; } = default!;

    [Inject]
    public IAuthService AuthService { private get; set; } = default!;

    [Inject]
    public IDialogService DialogService { private get; set; } = default!;

    [Inject]
    public BoardStateService BoardStateService { private get; set; } = default!;

    private List<BoardModel> _boards = [];

    private readonly int _pageSize = 4;

    private int _boardsPagesCount;

    private int _selectedBoardsPage = 1;

    private bool _isLoading = false;

    private int _currentUserId;
    private SubscriptionType _subscriptionType;

    protected override async Task OnInitializedAsync()
    {
        await FetchBoards();

        BoardStateService.OnBoardListChanged += HandleBoardListChanged;
        _subscriptionType = await CurrentUserService.GetSubscriptionTypeAsync();
        _currentUserId = await CurrentUserService.GetUserId() ?? 0;
    }

    private async Task FetchBoards()
    {
        _isLoading = true;
        var result = await BoardsService.GetAllAsync(_selectedBoardsPage, _pageSize);

        if (!result.IsSuccess)
        {
            Snackbar.Add($"Error while fetching boards: {result.ErrorMessage}", Severity.Error);
            return;
        }

        var boardDtos = result.Value!;

        _boards = boardDtos.Items.Select(bd => bd.ToBoardModel()).ToList();
        _boardsPagesCount = (int)Math.Ceiling((double)boardDtos.TotalCount / _pageSize);

        _isLoading = false;
    }

    private async Task OnCreateBoardClicked()
    {
        var usersBoardsCountResult = await BoardsService.GetCountAsync(_currentUserId);
        
        if (!usersBoardsCountResult.IsSuccess)
        {
            Snackbar.Add($"Error while fetching user's boards count: {usersBoardsCountResult.ErrorMessage}", Severity.Error);
        }

        var usersBoardsCount = usersBoardsCountResult.Value;

        if (usersBoardsCount >= 3 && _subscriptionType == SubscriptionType.Free)
        {
            Nav.NavigateTo("/subscription");
        }   

        var options = new DialogOptions { MaxWidth = MaxWidth.Medium, FullWidth = true };

        var dialog = await DialogService.ShowAsync<CreateBoardDialog>(string.Empty, options);

        var dialogResult = await dialog.Result;

        if (dialogResult!.Data is not null)
        {
            await FetchBoards();
        }
    }

    private async void HandleBoardListChanged()
    {
        await FetchBoards();
        StateHasChanged();
    }

    private async Task OnPageChanged(int selectedPage)
    {
        _selectedBoardsPage = selectedPage;

        await FetchBoards();
        StateHasChanged();
    }

    private void OnBoardClicked(int boardId)
    {
        Nav.NavigateTo($"/boards/{boardId}");
    }

        private void OnArchiveClicked()
        {
            Nav.NavigateTo($"/archive");
        }
    }
