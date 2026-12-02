namespace uni_todolist.TaskServices.TaskStorage
{
    public interface ITaskStorage
    {
        Task InitializeDatabaseAsync();

        Task<List<TaskItem>> LoadTasksAsync();

        Task<List<TaskCategory>> LoadCategoriesAsync();

        Task SaveTasksAsync(IEnumerable<TaskItem> tasks);

        Task SaveCategoriesAsync(IEnumerable<TaskCategory> categories);

        Task DeleteTaskAsync(Guid taskId);

        Task DeleteCategoryAsync(Guid categoryId);
    }
}
