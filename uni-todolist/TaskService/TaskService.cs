using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using uni_todolist.TaskServices.TaskStorage;

namespace uni_todolist.TaskServices
{

    public class TaskService
    {
        private readonly ITaskStorage _storage;

        public List<TaskItem> Tasks { get; private set; } = new();

        public List<TaskCategory> Categories { get; private set; } = new();

        public TaskService(ITaskStorage storage)
        {
            _storage = storage;
        }

        public async Task InitializeAsync()
        {
            await _storage.InitializeDatabaseAsync();
            Tasks = await _storage.LoadTasksAsync();
            Categories = await _storage.LoadCategoriesAsync();
        }

        public async Task SaveAsync()
        {
            await _storage.SaveTasksAsync(Tasks);
            await _storage.SaveCategoriesAsync(Categories);
        }

        public async Task SaveTaskOrderAsync(IEnumerable<TaskItem> siblings)
        {
            var orderedSiblings = siblings.ToList();
            for (var index = 0; index < orderedSiblings.Count; index++)
            {
                orderedSiblings[index].SortOrder = index;
            }

            await SaveAsync();
        }

        public async Task RemoveTaskAsync(TaskItem task)
        {
            var removedIds = Tasks
                .Where(item => item.Id == task.Id || item.ParentTaskId == task.Id)
                .Select(item => item.Id)
                .ToHashSet();
            Tasks.RemoveAll(item => removedIds.Contains(item.Id));
            await _storage.DeleteTaskAsync(task.Id);
        }

        public async Task RemoveCategoryAsync(TaskCategory category)
        {
            Categories.RemoveAll(item => item.Id == category.Id);
            foreach (var task in Tasks)
            {
                task.Categories = task.Categories.Where(item => item.Id != category.Id).ToList();
            }

            await _storage.DeleteCategoryAsync(category.Id);
        }
    }

    public class TaskItem : INotifyPropertyChanged
    {
        private bool _isCompleted;

        public event PropertyChangedEventHandler? PropertyChanged;

        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = "New Task";
        public string Description { get; set; } = "Description";
        public int SortOrder { get; set; }
        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted == value)
                {
                    return;
                }

                _isCompleted = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCompleted)));
            }
        }
        public Guid? ParentTaskId { get; set; }
        public TaskItem? ParentTask { get; set; }
        public ICollection<TaskCategory> Categories { get; set; } = new List<TaskCategory>();
        public ICollection<TaskItem> Subtasks { get; set; } = new List<TaskItem>();
    }

    public class TaskCategory
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = "New Category";
        public string ColorHex { get; set; } = "#FFFFFF";
    }
}
