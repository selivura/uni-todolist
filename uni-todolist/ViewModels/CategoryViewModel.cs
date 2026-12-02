using System.Text.RegularExpressions;
using uni_todolist.Services;
using uni_todolist.TaskServices;

namespace uni_todolist.ViewModels;

public sealed class CategoryViewModel : ObservableObject, IQueryAttributable
{
    private readonly TaskService _taskService;
    private readonly IDialogService _dialogService;
    private Guid _taskId;
    private string _name = string.Empty;
    private string _colorHex = "#FF0000";

    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string ColorHex { get => _colorHex; set => SetProperty(ref _colorHex, value); }
    public IReadOnlyList<string> PresetColors => ["#FF0000", "#0000FF", "#008000", "#FFFF00"];

    public Command<string> SelectColorCommand { get; }
    public Command SaveAndAddCommand { get; }
    public Command CancelCommand { get; }

    public CategoryViewModel(TaskService taskService, IDialogService dialogService)
    {
        _taskService = taskService;
        _dialogService = dialogService;
        SelectColorCommand = new Command<string>(color => ColorHex = color);
        SaveAndAddCommand = new Command(async () => await SaveAndAddAsync());
        CancelCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("taskId", out var taskId) && Guid.TryParse(taskId?.ToString(), out var id))
        {
            _taskId = id;
        }
    }

    private async Task SaveAndAddAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            await _dialogService.AlertAsync("Invalid category", "A category name is required.", "OK");
            return;
        }

        if (!Regex.IsMatch(ColorHex.Trim(), "^#[0-9A-Fa-f]{6}$"))
        {
            await _dialogService.AlertAsync("Invalid color", "Use a HEX color in the #RRGGBB format.", "OK");
            return;
        }

        var category = new TaskCategory { Name = Name.Trim(), ColorHex = ColorHex.Trim().ToUpperInvariant() };
        _taskService.Categories.Add(category);
        var task = _taskService.Tasks.FirstOrDefault(item => item.Id == _taskId);
        if (task is not null && task.Categories.All(item => item.Id != category.Id))
        {
            task.Categories = task.Categories.Append(category).ToList();
        }

        await _taskService.SaveAsync();
        await Shell.Current.GoToAsync("..");
    }
}
