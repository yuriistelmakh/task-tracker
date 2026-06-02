using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor;
using TaskTracker.Domain.DTOs.Boards;
using TaskTracker.Domain.DTOs.Columns;
using TaskTracker.Domain.DTOs.Tasks;
using TaskTracker.Domain.Enums;
using TaskTracker.Services.Abstraction.Interfaces.Services;
using TaskTracker.WebApp.Components.Pages.VideoCall;
using TaskTracker.WebApp.Components.Shared;
using TaskTracker.WebApp.Models;
using TaskTracker.WebApp.Models.Mapping;
using TaskTracker.WebApp.Models.Tasks;

namespace TaskTracker.WebApp.Components.Pages.Board;

public partial class Board : IAsyncDisposable
{
    private const int DefaultHeaderMembersToShow = 3;

    [Parameter]
    public int BoardId { get; set; }

    [Inject]
    public IBoardsService BoardsService { get; private set; } = default!;

    [Inject]
    public IColumnsService ColumnsService { get; private set; } = default!;

    [Inject]
    public ITasksService TasksService { get; private set; } = default!;

    [Inject]
    public IBoardMembersService BoardMembersService { get; private set; } = default!;

    [Inject]
    public ICurrentUserService CurrentUserService { get; private set; } = default!;

    [Inject]
    public IBoardHubClient BoardHubClient { get; private set; } = default!;

    [Inject]
    public BoardStateService BoardStateService { get; private set; } = default!;

    [Inject]
    public ISnackbar Snackbar { get; private set; } = default!;

    [Inject]
    public IDialogService DialogService { get; private set; } = default!;

    [Inject]
    public NavigationManager Nav { get; private set; } = default!;

    [Inject]
    public IJSRuntime JS { get; set; } = default!;

    [Inject]
    public IVideoChatService VideoChatService { get; set; } = default!;

    // Board state
    private string _backgroundColor = string.Empty;
    private string _boardTitle = string.Empty;
    private bool _isBoardReadOnly;

    private List<ColumnModel> _columns = [];
    private List<TaskSummaryModel> _allTasks = [];

    // Members / header state
    private HashSet<int> _pendingMemberIds = [];
    private List<MemberModel> _boardMembers = [];
    private List<MemberModel> _visibleHeaderMembers = [];
    private int _hiddenHeaderMembersCount;
    private int? _hoveredMemberId;

    // Search
    private TaskSummaryModel? _taskSearchInput;

    // Current user context
    private int _currentUserId;
    private BoardRole _currentUserRole;

    // UI state
    private bool _isAddColumnOpen;
    private string _addColumnTitle = string.Empty;
    private bool _isReorderingColumns;

    // Video call state
    private bool _hasActiveCall;
    private int _activeCallParticipantsCount;
    private System.Threading.Timer? _callStatusTimer;

    // Subscription
    private SubscriptionType _ownerSubscriptionType;

    // Drag & drop
    private MudDropContainer<TaskSummaryModel> _taskDropContainer = default!;
    private MudDropContainer<ColumnModel> _columnDropContainer = default!;
    private long _dropContainerVersion;

    // ----------------------------
    // Lifecycle
    // ----------------------------

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await JS.InvokeVoidAsync("registerPageAutoScroll");
        }
    }

    protected override async Task OnInitializedAsync()
    {
        BoardStateService.OnBoardSettingsChanged += HandleBoardSettingsChanged;

        var userId = await CurrentUserService.GetUserId();

        if (userId is null)
        {
            Snackbar.Add($"User id was not found", Severity.Error);
            return;
        }

        _currentUserId = userId.Value;

        var currentUserResult = await BoardMembersService.GetByIdAsync(BoardId, userId.Value);

        if (!currentUserResult.IsSuccess)
        {
            Snackbar.Add($"Error while fetching the current user as a member: {currentUserResult.ErrorMessage}", Severity.Error);
            return;
        }

        _currentUserRole = currentUserResult.Value!.Role;

        await FetchBoard();

        var membersResult = await BoardMembersService.GetAllAsync(BoardId);

        if (!membersResult.IsSuccess)
        {
            Snackbar.Add($"Error getting board members: {membersResult.ErrorMessage}", Severity.Error);
            return;
        }

        _boardMembers = membersResult.Value!.Select(m => m.ToMemberModel()).ToList();

        var currentMember = _boardMembers.FirstOrDefault(m => m.Id == _currentUserId);
        if (currentMember is not null)
        {
            currentMember.IsOnline = true;
        }

        await UpdateHeader();

        BoardHubClient.OnBoardChanged += HandleOnBoardChanged;
        BoardHubClient.OnTaskCreated += HandleOnNewTaskCreated;
        BoardHubClient.OnTaskUpdated += HandleOnTaskUpdated;
        BoardHubClient.OnTaskDeleted += HandleOnTaskDeleted;
        BoardHubClient.OnColumnCreated += HandleOnColumnCreated;
        BoardHubClient.OnColumnUpdated += HandleOnColumnUpdated;
        BoardHubClient.OnColumnDeleted += HandleOnColumnDeleted;
        BoardHubClient.OnOnlineUsersUpdated += HandleOnOnlineUsersUpdated;

        await BoardHubClient.ConnectAsync();
        await BoardHubClient.JoinBoardGroupAsync(BoardId, _currentUserId);

        await CheckActiveCall();
        _callStatusTimer = new System.Threading.Timer(async _ => await CheckActiveCall(), null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
    }

    public async ValueTask DisposeAsync()
    {
        BoardStateService.OnBoardSettingsChanged -= HandleBoardSettingsChanged;

        BoardHubClient.OnBoardChanged -= HandleOnBoardChanged;
        BoardHubClient.OnTaskCreated -= HandleOnNewTaskCreated;
        BoardHubClient.OnTaskUpdated -= HandleOnTaskUpdated;
        BoardHubClient.OnTaskDeleted -= HandleOnTaskDeleted;
        BoardHubClient.OnColumnCreated -= HandleOnColumnCreated;
        BoardHubClient.OnColumnUpdated -= HandleOnColumnUpdated;
        BoardHubClient.OnColumnDeleted -= HandleOnColumnDeleted;
        BoardHubClient.OnOnlineUsersUpdated -= HandleOnOnlineUsersUpdated;

        await BoardHubClient.LeaveBoardGroupAsync(BoardId, _currentUserId);
        await BoardHubClient.DisconnectAsync();

        _callStatusTimer?.Dispose();
    }

    // ----------------------------
    // Hub notifications / external callbacks
    // ----------------------------

    private async Task UpdateHeader()
    {
        _boardMembers = _boardMembers
            .OrderByDescending(m => m.IsOnline)
            .ThenBy(m => m.DisplayName)
            .ToList();

        var onlineCount = _boardMembers.Count(m => m.IsOnline);

        var membersToShow = 0;

        if (onlineCount < DefaultHeaderMembersToShow)
        {
            membersToShow = DefaultHeaderMembersToShow;
        }
        else
        {
            membersToShow = onlineCount;
        }

        _visibleHeaderMembers = _boardMembers.Take(membersToShow).ToList();
        _hiddenHeaderMembersCount = Math.Max(0, _boardMembers.Count - membersToShow);

        await InvokeAsync(StateHasChanged);
    }

    private async void HandleOnOnlineUsersUpdated(int boardId, IReadOnlyCollection<int> userIds)
    {
        _pendingMemberIds = userIds.ToHashSet();

        foreach (var member in _boardMembers)
        {
            member.IsOnline = _pendingMemberIds.Contains(member.Id);
        }

        await UpdateHeader();

        _pendingMemberIds.Clear();
    }

    private async void HandleOnBoardChanged(int id)
    {
        if (id == BoardId)
        {
            await FetchBoard();
        }
    }

    private async void HandleOnNewTaskCreated(int boardId, TaskSummaryDto task)
    {
        if (BoardId != boardId || task.CreatedBy == _currentUserId)
        {
            return;
        }

        var taskModel = task.ToTaskSummaryModel();

        var column = _columns.FirstOrDefault(c => c.Id == taskModel.ColumnId);

        if (column is null)
        {
            Snackbar.Add($"Error while getting a new task");
            return;
        }

        column.Tasks.Add(taskModel);
        _allTasks.Add(taskModel);

        _taskDropContainer.Refresh();
    }

    private async void HandleOnTaskUpdated(int boardId, TaskSummaryDto task)
    {
        if (boardId != BoardId)
        {
            return;
        }

        var oldTask = _allTasks.FirstOrDefault(t => t.Id == task.Id);

        if (oldTask is null)
        {
            Snackbar.Add($"Error while getting an updated task");
            return;
        }

        oldTask.Title = task.Title;
        oldTask.Priority = task.Priority;
        oldTask.IsComplete = task.IsComplete;

        _taskDropContainer?.Refresh();
    }

    private async void HandleOnTaskDeleted(int boardId, int taskId)
    {
        if (boardId != BoardId)
        {
            return;
        }

        var taskToRemove = _allTasks.FirstOrDefault(t => t.Id == taskId);
        var column = _columns.FirstOrDefault(c => c.Id == taskToRemove?.ColumnId);

        if (taskToRemove is not null && column is not null)
        {
            _allTasks.Remove(taskToRemove);
            column.Tasks.Remove(taskToRemove);
            _taskDropContainer.Refresh();
        }
    }

    private async void HandleOnColumnCreated(int boardId, ColumnSummaryDto column)
    {
        if (boardId != BoardId || column.CreatedBy == _currentUserId)
        {
            return;
        }

        var columnModel = column.ToColumModel();

        _columns.Add(columnModel);

        await InvokeAsync(StateHasChanged);
    }

    private async void HandleOnColumnUpdated(int boardId, ColumnSummaryDto column)
    {
        if (boardId != BoardId)
        {
            return;
        }

        var columnToUpdate = _columns.FirstOrDefault(c => c.Id == column.Id);

        if (columnToUpdate is null)
        {
            Snackbar.Add($"Error while getting an updated column");
            return;
        }

        columnToUpdate.Title = column.Title;
        _columnDropContainer?.Refresh();
        await InvokeAsync(StateHasChanged);
    }

    private async void HandleOnColumnDeleted(int boardId, int columnId)
    {
        if (boardId != BoardId)
        {
            return;
        }

        var columnToRemove = _columns.FirstOrDefault(c => c.Id == columnId);

        if (columnToRemove is not null)
        {
            _columns.Remove(columnToRemove);
            await InvokeAsync(StateHasChanged);
        }
    }

    private async void HandleBoardSettingsChanged()
    {
        await FetchBoard();
        StateHasChanged();
    }

    // ----------------------------
    // Dialogs / navigation
    // ----------------------------

    private async Task OnShowAllMembersClicked()
    {
        var options = new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true };

        var parameters = new DialogParameters<AllMembersDialog>
        {
            { x => x.BoardId, BoardId }
        };

        await DialogService.ShowAsync<AllMembersDialog>(string.Empty, parameters, options);
    }

    private async Task OnTaskClicked(int taskId)
    {
        var parameters = new DialogParameters<TaskDialog>
        {
            { x => x.TaskId, taskId },
            { x => x.BoardId, BoardId },
            { x => x.CurrentUserRole, _currentUserRole },
            { x => x.IsBoardReadOnly, _isBoardReadOnly }
        };

        var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Large, FullWidth = true, };

        var dialog = await DialogService.ShowAsync<TaskDialog>(string.Empty, parameters, options);

        var result = await dialog.Result;

        if (result is not null && result.Data is not null)
        {
            var dialogResult = (TaskDialogResult)result.Data;

            if (dialogResult.Action == TaskDialogAction.Delete)
            {
                var taskToRemove = _allTasks.FirstOrDefault(t => t.Id == taskId);
                if (taskToRemove != null)
                {
                    _allTasks.Remove(taskToRemove);
                    _taskDropContainer.Refresh();
                }
            }
            else if (dialogResult.Action == TaskDialogAction.Update && dialogResult.Task is not null)
            {
                var updatedTask = dialogResult.Task;
                var taskInList = _allTasks.FirstOrDefault(t => t.Id == updatedTask.Id);

                if (taskInList is not null)
                {
                    taskInList.Title = updatedTask.Title;
                    taskInList.Priority = updatedTask.Priority;
                    taskInList.IsComplete = updatedTask.IsComplete;
                    _taskDropContainer.Refresh();
                }
            }
        }
    }

    private async void OnBoardSettingsClicked()
    {
        var parameters = new DialogParameters<BoardSettingsDialog>
        {
            { x => x.BoardId, BoardId }
        };

        var options = new DialogOptions { FullWidth = true, MaxWidth = MaxWidth.Medium };
        await DialogService.ShowAsync<BoardSettingsDialog>(string.Empty, parameters, options);
    }

    // ----------------------------
    // Search
    // ----------------------------

    private async Task<IEnumerable<TaskSummaryModel>> PerformTaskSearch(string prompt, CancellationToken token)
    {
        var result = await TasksService.SearchAsync(BoardId, prompt, 1, 4);

        if (!result.IsSuccess)
        {
            Snackbar.Add($"Error getting the tasks: {result.ErrorMessage}");
            return [];
        }

        return result.Value.Select(t => t.ToTaskSummaryModel()).ToList();
    }

    private async Task OnTaskSelectedFromSearch(TaskSummaryModel task)
    {
        await OnTaskClicked(task.Id);

        _taskSearchInput = null;
    }

    // ----------------------------
    // Column actions
    // ----------------------------

    private async Task HandleAddColumnEnter(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
        {
            await AddNewColumn();
        }
    }

    private void OnAddColumnClicked()
    {
        _isAddColumnOpen = true;
    }

    private void AddNewColumnClose()
    {
        _isAddColumnOpen = false;
        _addColumnTitle = string.Empty;
    }

    private async Task AddNewColumn()
    {
        if (string.IsNullOrEmpty(_addColumnTitle))
        {
            return;
        }

        var titleToSend = _addColumnTitle;

        var newColumn = new ColumnModel
        {
            Order = _columns.Count,
            Title = _addColumnTitle
        };

        _addColumnTitle = string.Empty;
        _isAddColumnOpen = false;

        _columns.Add(newColumn);

        var request = new CreateColumnRequest
        {
            Title = titleToSend,
            Order = newColumn.Order,
            BoardId = BoardId,
        };

        var result = await ColumnsService.CreateAsync(BoardId, request);

        if (!result.IsSuccess)
        {
            _columns.Remove(newColumn);
            _isAddColumnOpen = true;
            _addColumnTitle = titleToSend;

            Snackbar.Add($"Error occurred: {result.ErrorMessage}", Severity.Error);
            return;
        }

        newColumn.Id = result.Value;
    }

    private void HandleEditColumnEnter(KeyboardEventArgs args, ColumnModel column)
    {
        if (args.Key == "Enter")
        {
            EditColumn(column);
            column.IsEditing = false;
        }
    }

    private async void EditColumn(ColumnModel column)
    {
        if (string.IsNullOrEmpty(column.Title))
        {
            column.Title = column.OldTitle!;
            return;
        }

        var request = new UpdateColumnRequest
        {
            Title = column.Title,
            Order = column.Order
        };

        var result = await ColumnsService.UpdateAsync(BoardId, column.Id, request);

        if (!result.IsSuccess)
        {
            column.Title = column.OldTitle!;
            Snackbar.Add($"Error editing column: {result.ErrorMessage}");
        }

        column.IsEditing = false;
    }

    private void EditColumnClose(ColumnModel column)
    {
        column.Title = column.OldTitle!;
        column.IsEditing = false;
    }

    private void OnEditColumnClick(ColumnModel column)
    {
        column.IsEditing = true;
        column.OldTitle = column.Title;
    }

    private async Task OnDeleteColumnClick(ColumnModel column)
    {
        var parameters = new DialogParameters<CustomDialog>
        {
            { x => x.Title, "Warning" },
            { x => x.Description, "Are you sure you want to delete this column with all tasks inside?"},
            { x => x.MainButtonText, "Delete" },
            { x => x.MainButtonColor, Color.Error },
            { x => x.MainButtonVariant, Variant.Filled }
        };

        var options = new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true };

        var dialog = await DialogService.ShowAsync<CustomDialog>(string.Empty, parameters, options);

        var result = await dialog.Result;

        bool isConfirmed = false;

        if (result.Data is not null)
        {
            isConfirmed = (bool)result.Data;
        }

        if (isConfirmed)
        {
            var response = await ColumnsService.DeleteAsync(BoardId, column.Id);

            if (!response.IsSuccess)
            {
                Snackbar.Add($"Error while deleting column: {response.ErrorMessage}", Severity.Error);
                return;
            }

            _columns.Remove(column);
        }
    }

    private async Task OnDeleteBoardClicked()
    {
        var parameters = new DialogParameters<CustomDialog>
        {
            { x => x.Title, "Warning" },
            { x => x.Description, "Are you sure you want to delete this board with all its tasks? This is permanent."},
            { x => x.MainButtonText, "Delete" },
            { x => x.MainButtonColor, Color.Error },
            { x => x.MainButtonVariant, Variant.Filled }
        };

        var options = new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true };

        var dialog = await DialogService.ShowAsync<CustomDialog>(string.Empty, parameters, options);
        var result = await dialog.Result;

        if (result.Data is null || !(bool)result.Data)
        {
            return;
        }

        var response = await BoardsService.DeleteAsync(BoardId);

        if (!response.IsSuccess)
        {
            Snackbar.Add($"Error deleting board: {response.ErrorMessage}", Severity.Error);
            return;
        }

        Nav.NavigateTo("/");
    }

    private void ToggleReorderMode()
    {
        _isReorderingColumns = !_isReorderingColumns;
    }

    // ----------------------------
    // Task actions
    // ----------------------------

    private static void OnAddTaskClicked(ColumnModel column)
    {
        column.IsAddTaskOpen = true;
    }

    private async Task HandleAddTaskEnter(KeyboardEventArgs e, ColumnModel column)
    {
        if (e.Key == "Enter" && !e.ShiftKey)
        {
            await AddNewTask(column);
        }
    }

    private async Task AddNewTask(ColumnModel column)
    {
        if (string.IsNullOrEmpty(column.NewTaskTitle))
        {
            return;
        }

        var titleToSend = column.NewTaskTitle;

        var newTask = new TaskSummaryModel
        {
            Title = titleToSend,
            Priority = Priority.Medium,
            Order = column.Tasks.Count,
            ColumnId = column.Id
        };

        column.NewTaskTitle = string.Empty;
        column.IsAddTaskOpen = false;

        column.Tasks.Add(newTask);

        _allTasks.Add(newTask);

        _taskDropContainer.Refresh();

        var request = new CreateTaskRequest
        {
            ColumnId = column.Id,
            Order = newTask.Order,
            Title = titleToSend
        };

        var result = await TasksService.CreateAsync(BoardId, request);

        if (!result.IsSuccess)
        {
            column.Tasks.Remove(newTask);
            _allTasks.Remove(newTask);
            _taskDropContainer.Refresh();
            column.IsAddTaskOpen = true;
            column.NewTaskTitle = titleToSend;

            Snackbar.Add($"Error occurred: {result.ErrorMessage}", Severity.Error);
            return;
        }

        newTask.Id = result.Value;
    }

    private static void AddTaskClose(ColumnModel column)
    {
        column.IsAddTaskOpen = false;
        column.NewTaskTitle = string.Empty;
    }

    private async void OnCheckedChange(TaskSummaryModel task)
    {
        task.IsComplete = !task.IsComplete;

        var request = new ChangeTaskStatusRequest
        {
            IsComplete = task.IsComplete
        };

        _taskDropContainer.Refresh();

        var result = await TasksService.ChangeStatusAsync(BoardId, task.Id, request);

        if (!result.IsSuccess)
        {
            task.IsComplete = !task.IsComplete;

            Snackbar.Add($"Error occurred: {result.ErrorMessage}", Severity.Error);

            _taskDropContainer.Refresh();
        }
    }

    // ----------------------------
    // Drag & drop
    // ----------------------------

    private async Task OnColumnDropped(MudItemDropInfo<ColumnModel> dropItem)
    {
        if (_currentUserRole < BoardRole.Member || _isBoardReadOnly)
        {
            _columnDropContainer.Refresh();
            return;
        }

        var newIndex = dropItem.IndexInZone;

        var column = dropItem.Item;
        _columns.Remove(column);

        newIndex = Math.Clamp(newIndex, 0, _columns.Count);
        _columns.Insert(newIndex, column);

        for (int i = 0; i < _columns.Count; i++)
        {
            _columns[i].Order = i;
        }

        _columnDropContainer.Refresh();

        var request = new ReorderBoardColumnsRequest
        {
            MoveColumnRequests = _columns.Select(c => new MoveColumnRequest
            {
                ColumnId = c.Id,
                NewOrder = c.Order
            }).ToList()
        };

        var result = await BoardsService.ReorderColumnsAsync(BoardId, request);

        if (!result.IsSuccess)
        {
            Snackbar.Add($"Error moving column: {result.ErrorMessage}", Severity.Error);

            await OnInitializedAsync();
            _columnDropContainer.Refresh();
        }
    }

    private async Task TaskDropped(MudItemDropInfo<TaskSummaryModel> dropItem)
    {
        if (_currentUserRole < BoardRole.Member || _isBoardReadOnly)
        {
            _taskDropContainer.Refresh();
            return;
        }

        var originalColumnId = dropItem.Item.ColumnId;
        var originalOrder = dropItem.Item.Order;
        var newColumnId = int.Parse(dropItem.DropzoneIdentifier);

        dropItem.Item.ColumnId = newColumnId;

        var tasksInTargetColumn = _allTasks
            .Where(x => x.ColumnId == newColumnId && x.Id != dropItem.Item.Id)
            .OrderBy(x => x.Order)
            .ToList();

        var newIndex = Math.Clamp(dropItem.IndexInZone, 0, tasksInTargetColumn.Count);
        tasksInTargetColumn.Insert(newIndex, dropItem.Item);

        for (int i = 0; i < tasksInTargetColumn.Count; i++)
        {
            tasksInTargetColumn[i].Order = i;
        }

        var request = new ReorderColumnTasksRequest
        {
            MovedTaskId = dropItem.Item.Id,
            MoveTaskRequests = tasksInTargetColumn.Select(t => new MoveTaskRequest
            {
                TaskId = t.Id,
                NewOrder = t.Order
            }).ToList()
        };

        if (originalColumnId != newColumnId)
        {
            var tasksInSourceColumn = _allTasks
                .Where(x => x.ColumnId == originalColumnId)
                .OrderBy(x => x.Order)
                .ToList();

            for (int i = 0; i < tasksInSourceColumn.Count; i++)
            {
                tasksInSourceColumn[i].Order = i;
            }

            request.MoveTaskRequests = request.MoveTaskRequests
                .Concat(tasksInSourceColumn.Select(t => new MoveTaskRequest
                {
                    TaskId = t.Id,
                    NewOrder = t.Order
                }))
                .ToList();
        }

        _allTasks = _allTasks
            .OrderBy(t => t.ColumnId)
            .ThenBy(t => t.Order)
            .ToList();

        var result = await ColumnsService.ReorderAsync(BoardId, newColumnId, request);

        if (!result.IsSuccess)
        {
            dropItem.Item.ColumnId = originalColumnId;
            dropItem.Item.Order = originalOrder;

            _allTasks = _allTasks.OrderBy(t => t.ColumnId).ThenBy(t => t.Order).ToList();

            _taskDropContainer.Refresh();
            Snackbar.Add($"Error moving task: {result.ErrorMessage}", Severity.Error);
        }
    }

    // ----------------------------
    // Video Call
    // ----------------------------

    private async Task CheckActiveCall()
    {
        try
        {
            var result = await VideoChatService.GetActiveCallInfoAsync(BoardId);

            if (result.IsSuccess && result.Value is not null)
            {
                var hasChanged = _hasActiveCall != result.Value.HasActiveCall ||
                                _activeCallParticipantsCount != result.Value.ParticipantsCount;

                _hasActiveCall = result.Value.HasActiveCall;
                _activeCallParticipantsCount = result.Value.ParticipantsCount;

                if (hasChanged)
                {
                    await InvokeAsync(StateHasChanged);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to check active call: {ex.Message}");
        }
    }

    private bool _canJoinVideoCall => _ownerSubscriptionType >= SubscriptionType.TaskTrackerPlus;

    private bool _isVideoCallAtParticipantLimit =>
        _ownerSubscriptionType == SubscriptionType.TaskTrackerPlus &&
        _hasActiveCall &&
        _activeCallParticipantsCount >= 20;

    private string _videoCallTooltip
    {
        get
        {
            if (_isVideoCallAtParticipantLimit)
                return "Participant limit reached (20 max on TaskTracker+)";
            return _hasActiveCall
                ? $"Join active call ({_activeCallParticipantsCount} participant{(_activeCallParticipantsCount != 1 ? "s" : "")})"
                : "Start video call";
        }
    }

    private async Task VideoCallClicked()
    {
        if (!_canJoinVideoCall)
        {
            Snackbar.Add("Video calls require TaskTracker+ subscription or higher", Severity.Warning);
            return;
        }

        if (_isVideoCallAtParticipantLimit)
        {
            Snackbar.Add("Cannot join: participant limit reached (20 max on TaskTracker+)", Severity.Warning);
            return;
        }

        var parameters = new DialogParameters<JoinCallDialog>
        {
            { x => x.BoardId, BoardId }
        };

        var options = new DialogOptions
        {
            MaxWidth = MaxWidth.Small,
            FullWidth = true,
            CloseOnEscapeKey = true
        };

        var dialog = await DialogService.ShowAsync<JoinCallDialog>(string.Empty, parameters, options);
        var result = await dialog.Result;

        if (result is not null && !result.Canceled && result.Data is JoinCallDialogResult dialogResult)
        {
            var videoParam = dialogResult.IsVideoEnabled ? "true" : "false";
            var audioParam = dialogResult.IsAudioEnabled ? "true" : "false";

            Nav.NavigateTo($"/call/{BoardId}?video={videoParam}&audio={audioParam}");
        }
    }

    // ----------------------------
    // Helpers
    // ----------------------------

    private async Task FetchBoard()
    {
        var boardResult = await BoardsService.GetAsync(BoardId);

        if (!boardResult.IsSuccess)
        {
            return;
        }

        var boardDto = boardResult.Value!;

        _backgroundColor = boardDto.BackgroundColor;
        _boardTitle = boardDto.Title;
        _isBoardReadOnly = boardDto.IsReadOnly;
        _ownerSubscriptionType = boardDto.OwnerSubscriptionType;

        _columns = boardDto.Columns.Select(c => c.ToColumModel())
            .OrderBy(c => c.Order)
            .ToList();

        _allTasks = boardDto.Columns
            .SelectMany(c => c.Tasks.Select(t => t.ToTaskSummaryModel()))
            .OrderBy(t => t.ColumnId)
            .ThenBy(t => t.Order)
            .ToList();

        _taskDropContainer?.Refresh();
        _columnDropContainer?.Refresh();

        _dropContainerVersion++;

        await InvokeAsync(StateHasChanged);
    }

    private static string GetColorForPriority(Priority priority) => priority switch
    {
        Priority.High => "var(--mud-palette-error)",
        Priority.Medium => "var(--mud-palette-warning)",
        Priority.Low => "var(--mud-palette-success-darken)",
        _ => "var(--mud-palette-divider)"
    };
}
