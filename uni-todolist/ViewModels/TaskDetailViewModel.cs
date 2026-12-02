using System.Collections.ObjectModel;
using uni_todolist.Services;
using uni_todolist.TaskServices;

namespace uni_todolist.ViewModels;

public sealed class TaskDetailViewModel : ObservableObject, IQueryAttributable
{
    private readonly TaskService _taskService;
    private readonly IDialogService _dialogService;
    private TaskItem? _task;
    private Guid? _taskId;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private bool _isCompleted;
    private bool _isNew;
    private Guid? _parentTaskId;
    private bool _loaded;

    public ObservableCollection<TaskCategory> Categories { get; } = new();

    public ObservableCollection<TaskItem> Subtasks { get; } = new();
    public ObservableCollection<TaskCategory> AvailableCategories { get; } = new();

    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public bool IsCompleted { get => _isCompleted; set => SetProperty(ref _isCompleted, value); }
    public bool IsCategoryPickerVisible { get; private set; }
    public bool CanCreateSubtask => !_isNew && _task is not null;

    public Command SaveCommand { get; }
    public Command BackCommand { get; }
    public Command AddCategoryCommand { get; }
    public Command<TaskCategory> AddExistingCategoryCommand { get; }
    public Command<TaskCategory> RemoveCategoryCommand { get; }
    public Command<TaskCategory> RemoveAvailableCategoryCommand { get; }
    public Command CreateCategoryCommand { get; }
    public Command AddSubtaskCommand { get; }
    public Command<TaskItem> OpenSubtaskCommand { get; }
    public Command<TaskItem> RemoveSubtaskCommand { get; }
    public Command<TaskItem> MoveSubtaskUpCommand { get; }
    public Command<TaskItem> MoveSubtaskDownCommand { get; }

    public TaskDetailViewModel(TaskService taskService, IDialogService dialogService)
    {
        _taskService = taskService;
        _dialogService = dialogService;
        SaveCommand = new Command(async () => await SaveAsync());
        BackCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
        AddCategoryCommand = new Command(ToggleCategoryPicker);
        AddExistingCategoryCommand = new Command<TaskCategory>(AddCategory);
        RemoveCategoryCommand = new Command<TaskCategory>(RemoveCategory);
        RemoveAvailableCategoryCommand = new Command<TaskCategory>(async category => await RemoveAvailableCategoryAsync(category));
        CreateCategoryCommand = new Command(async () => await CreateCategoryAsync());
        AddSubtaskCommand = new Command(async () => await CreateSubtaskAsync(), () => CanCreateSubtask);
        OpenSubtaskCommand = new Command<TaskItem>(OpenSubtask);
        RemoveSubtaskCommand = new Command<TaskItem>(async subtask => await RemoveSubtaskAsync(subtask));
        MoveSubtaskUpCommand = new Command<TaskItem>(async subtask => await MoveSubtaskAsync(subtask, -1));
        MoveSubtaskDownCommand = new Command<TaskItem>(async subtask => await MoveSubtaskAsync(subtask, 1));
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _isNew = query.TryGetValue("newTask", out var newValue) && newValue is true;
        if (query.TryGetValue("taskId", out var idValue) && Guid.TryParse(idValue?.ToString(), out var id))
        {
            _taskId = id;
            _task = _taskService.Tasks.FirstOrDefault(task => task.Id == id);
        }

        if (query.TryGetValue("parentTaskId", out var parentValue) && Guid.TryParse(parentValue?.ToString(), out var parentId))
        {
            _parentTaskId = parentId;
        }

        _loaded = false;
    }

    public async Task LoadAsync()
    {
        await _taskService.InitializeAsync();
        if (_taskId is not null)
        {
            _task = _taskService.Tasks.FirstOrDefault(task => task.Id == _taskId.Value);
        }

        if (_task is null)
        {
            _isNew = true;
            _task = new TaskItem();
        }

        Title = _task.Title;
        Description = _task.Description;
        IsCompleted = _task.IsCompleted;
        Replace(Categories, _task.Categories);
        Replace(Subtasks, _task.Subtasks.OrderBy(subtask => subtask.SortOrder).ThenBy(subtask => subtask.Id));
        RefreshAvailableCategories();
        OnPropertyChanged(nameof(CanCreateSubtask));
        AddSubtaskCommand.ChangeCanExecute();
        _loaded = true;
    }

    public void RefreshAvailableCategories()
    {
        AvailableCategories.Clear();
        var assignedIds = Categories.Select(category => category.Id).ToHashSet();
        foreach (var category in _taskService.Categories.Where(category => !assignedIds.Contains(category.Id)))
        {
            AvailableCategories.Add(category);
        }
    }

    private void ToggleCategoryPicker()
    {
        IsCategoryPickerVisible = !IsCategoryPickerVisible;
        OnPropertyChanged(nameof(IsCategoryPickerVisible));
        RefreshAvailableCategories();
    }

    private void AddCategory(TaskCategory? category)
    {
        if (category is null || Categories.Any(existing => existing.Id == category.Id))
        {
            return;
        }

        Categories.Add(category);
        _task!.Categories = Categories.ToList();
        RefreshAvailableCategories();
    }

    private void RemoveCategory(TaskCategory? category)
    {
        if (category is null)
        {
            return;
        }

        Categories.Remove(category);
        _task!.Categories = Categories.ToList();
        RefreshAvailableCategories();
    }

    private async Task RemoveAvailableCategoryAsync(TaskCategory? category)
    {
        if (category is null)
        {
            return;
        }

        await _taskService.RemoveCategoryAsync(category);
        RefreshAvailableCategories();
    }

    private async Task CreateCategoryAsync()
    {
        if (!await EnsureTaskPersistedAsync())
        {
            return;
        }

        await Shell.Current.GoToAsync(nameof(CategoryPage), new Dictionary<string, object> { ["taskId"] = _task!.Id });
    }

    private async Task CreateSubtaskAsync()
    {
        if (!await EnsureTaskPersistedAsync())
        {
            return;
        }

        await Shell.Current.GoToAsync(nameof(TaskPage), new Dictionary<string, object>
        {
            ["newTask"] = true,
            ["parentTaskId"] = _task!.Id
        });
    }

    private async Task<bool> EnsureTaskPersistedAsync()
    {
        if (_taskService.Tasks.Contains(_task!))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            await _dialogService.AlertAsync("Invalid task", "A title is required before adding a child item.", "OK");
            return false;
        }

        _task!.Title = Title.Trim();
        _task.Description = Description?.Trim() ?? string.Empty;
        _task.IsCompleted = IsCompleted;
        _task.Categories = Categories.ToList();
        _taskService.Tasks.Add(_task);
        await _taskService.SaveAsync();
        return true;
    }

    private async void OpenSubtask(TaskItem task) =>
        await Shell.Current.GoToAsync(nameof(TaskPage), new Dictionary<string, object> { ["taskId"] = task.Id });

    private async Task MoveSubtaskAsync(TaskItem? subtask, int direction)
    {
        if (subtask is null)
        {
            return;
        }

        var index = Subtasks.IndexOf(subtask);
        var targetIndex = index + direction;
        if (index < 0 || targetIndex < 0 || targetIndex >= Subtasks.Count)
        {
            return;
        }

        Subtasks.Move(index, targetIndex);
        await _taskService.SaveTaskOrderAsync(Subtasks);
    }

    private async Task RemoveSubtaskAsync(TaskItem? subtask)
    {
        if (subtask is null)
        {
            return;
        }

        var confirmed = await _dialogService.ConfirmAsync(
            "Remove subtask",
            $"Remove '{subtask.Title}' and its subtasks?",
            "Remove",
            "Cancel");
        if (!confirmed)
        {
            return;
        }

        await _taskService.RemoveTaskAsync(subtask);
        Subtasks.Remove(subtask);
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            await _dialogService.AlertAsync("Invalid task", "A title is required.", "OK");
            return;
        }

        _task!.Title = Title.Trim();
        _task.Description = Description?.Trim() ?? string.Empty;
        _task.IsCompleted = IsCompleted;
        _task.ParentTaskId ??= _parentTaskId;
        _task.Categories = Categories.ToList();
        if (_isNew && !_taskService.Tasks.Contains(_task))
        {
            _taskService.Tasks.Add(_task);
        }

        await _taskService.SaveAsync();
        await Shell.Current.GoToAsync("..");
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }
}
