using System.Collections.ObjectModel;
using System.ComponentModel;
using uni_todolist.Services;
using uni_todolist.TaskServices;

namespace uni_todolist.ViewModels;

public sealed class TaskListViewModel : ObservableObject
{
    private readonly TaskService _taskService;
    private readonly IDialogService _dialogService;
    private bool _isLoaded;

    public ObservableCollection<TaskItem> Tasks { get; } = new();

    public Command CreateTaskCommand { get; }
    public Command<TaskItem> OpenTaskCommand { get; }
    public Command<TaskItem> RemoveTaskCommand { get; }
    public Command<TaskItem> MoveTaskUpCommand { get; }
    public Command<TaskItem> MoveTaskDownCommand { get; }

    public TaskListViewModel(TaskService taskService, IDialogService dialogService)
    {
        _taskService = taskService;
        _dialogService = dialogService;
        CreateTaskCommand = new Command(async () => await CreateTaskAsync());
        OpenTaskCommand = new Command<TaskItem>(async task => await OpenTaskAsync(task));
        RemoveTaskCommand = new Command<TaskItem>(async task => await RemoveTaskAsync(task));
        MoveTaskUpCommand = new Command<TaskItem>(async task => await MoveTaskAsync(task, -1));
        MoveTaskDownCommand = new Command<TaskItem>(async task => await MoveTaskAsync(task, 1));
    }

    public async Task LoadAsync()
    {
        await _taskService.InitializeAsync();
        Tasks.Clear();
        foreach (var task in _taskService.Tasks
            .Where(task => task.ParentTaskId is null)
            .OrderBy(task => task.SortOrder)
            .ThenBy(task => task.Id))
        {
            SubscribeToCompletionChanges(task);
            Tasks.Add(task);
        }

        _isLoaded = true;
    }

    public async Task RefreshAsync()
    {
        if (!_isLoaded)
        {
            await LoadAsync();
            return;
        }

        await _taskService.InitializeAsync();
        Tasks.Clear();
        foreach (var task in _taskService.Tasks
            .Where(task => task.ParentTaskId is null)
            .OrderBy(task => task.SortOrder)
            .ThenBy(task => task.Id))
        {
            SubscribeToCompletionChanges(task);
            Tasks.Add(task);
        }
    }

    private void SubscribeToCompletionChanges(TaskItem task)
    {
        task.PropertyChanged -= OnTaskPropertyChanged;
        task.PropertyChanged += OnTaskPropertyChanged;
    }

    private async void OnTaskPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TaskItem.IsCompleted))
        {
            await _taskService.SaveAsync();
        }
    }

    private static Task OpenTaskAsync(TaskItem task) =>
        Shell.Current.GoToAsync(nameof(TaskPage), new Dictionary<string, object> { ["taskId"] = task.Id });

    private static Task CreateTaskAsync() =>
        Shell.Current.GoToAsync(nameof(TaskPage), new Dictionary<string, object> { ["newTask"] = true });

    private async Task MoveTaskAsync(TaskItem? task, int direction)
    {
        if (task is null)
        {
            return;
        }

        var index = Tasks.IndexOf(task);
        var targetIndex = index + direction;
        if (index < 0 || targetIndex < 0 || targetIndex >= Tasks.Count)
        {
            return;
        }

        Tasks.Move(index, targetIndex);
        await _taskService.SaveTaskOrderAsync(Tasks);
    }

    private async Task RemoveTaskAsync(TaskItem? task)
    {
        if (task is null)
        {
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Remove task",
            $"Remove '{task.Title}' and its subtasks?",
            "Remove",
            "Cancel");
        if (!confirmed)
        {
            return;
        }

        await _taskService.RemoveTaskAsync(task);
        Tasks.Remove(task);
    }
}
