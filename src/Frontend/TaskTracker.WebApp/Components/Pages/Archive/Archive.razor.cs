using Microsoft.AspNetCore.Components;
using MudBlazor;
using TaskTracker.Services.Abstraction.Interfaces.Services;
using TaskTracker.WebApp.Components.Shared;
using TaskTracker.WebApp.Models;
using TaskTracker.WebApp.Models.Mapping;

namespace TaskTracker.WebApp.Components.Pages.Archive;

public partial class Archive
{
    [Inject]
    public IBoardsService BoardsService { private get; set; } = default!;

    [Inject]
    public ISnackbar Snackbar { private get; set; } = default!;

    [Inject]
    public IDialogService DialogService { private get; set; } = default!;

    [Inject]
    public NavigationManager Nav { private get; set; } = default!;

    private List<ArchivedBoardModel> _boards = [];
    private readonly int _pageSize = 4;
    private int _boardsPagesCount;
    private int _selectedBoardsPage = 1;
    private int _totalBoardsCount;
    private bool _isLoading = false;

    protected override async Task OnInitializedAsync()
    {
        await FetchArchivedBoards();
    }

    private async Task FetchArchivedBoards()
    {
        _isLoading = true;
        var result = await BoardsService.GetArchivedAsync(_selectedBoardsPage, _pageSize);

        if (!result.IsSuccess)
        {
            Snackbar.Add($"Error while fetching archived boards: {result.ErrorMessage}", Severity.Error);
            _isLoading = false;
            return;
        }

        var boardDtos = result.Value!;
        _boards = boardDtos.Items.Select(bd => bd.ToArchivedBoardModel()).ToList();
        _boardsPagesCount = (int)Math.Ceiling((double)boardDtos.TotalCount / _pageSize);
        _totalBoardsCount = boardDtos.TotalCount;
        _isLoading = false;
    }

    private async Task OnUnarchiveClicked(int boardId)
    {
        var parameters = new DialogParameters<CustomDialog>
        {
            { x => x.Title, "Unarchive Board" },
            { x => x.Description, "Are you sure you want to restore this board?" },
            { x => x.MainButtonText, "Restore" },
            { x => x.MainButtonColor, Color.Primary },
            { x => x.MainButtonVariant, Variant.Filled }
        };

        var options = new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true };
        var dialog = await DialogService.ShowAsync<CustomDialog>(string.Empty, parameters, options);
        var result = await dialog.Result;

        if (result.Data is not bool confirmed || !confirmed)
        {
            return;
        }

        var unarchiveResult = await BoardsService.UnarchiveAsync(boardId);

        if (!unarchiveResult.IsSuccess)
        {
            Snackbar.Add($"Error unarchiving board: {unarchiveResult.ErrorMessage}", Severity.Error);
            return;
        }

        Snackbar.Add("Board restored successfully", Severity.Success);
        await FetchArchivedBoards();
    }

    private async Task OnPageChanged(int page)
    {
        _selectedBoardsPage = page;
        await FetchArchivedBoards();
    }
}
