using Microsoft.EntityFrameworkCore;

namespace uni_todolist.TaskServices.TaskStorage
{
    public class EfTaskStorage : ITaskStorage
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public EfTaskStorage(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task InitializeDatabaseAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await context.Database.EnsureCreatedAsync();

            var connection = context.Database.GetDbConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info('Tasks');";
            await using var reader = await command.ExecuteReaderAsync();

            var hasCompletionColumn = false;
            while (await reader.ReadAsync())
            {
                if (string.Equals(reader.GetString(1), "IsCompleted", StringComparison.OrdinalIgnoreCase))
                {
                    hasCompletionColumn = true;
                    break;
                }
            }

            if (!hasCompletionColumn)
            {
                await context.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE Tasks ADD COLUMN IsCompleted INTEGER NOT NULL DEFAULT 0;");
            }

            var hasSortOrderColumn = false;
            await using var sortOrderCommand = connection.CreateCommand();
            sortOrderCommand.CommandText = "PRAGMA table_info('Tasks');";
            await using var sortOrderReader = await sortOrderCommand.ExecuteReaderAsync();
            while (await sortOrderReader.ReadAsync())
            {
                if (string.Equals(sortOrderReader.GetString(1), "SortOrder", StringComparison.OrdinalIgnoreCase))
                {
                    hasSortOrderColumn = true;
                    break;
                }
            }

            if (!hasSortOrderColumn)
            {
                await context.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE Tasks ADD COLUMN SortOrder INTEGER NOT NULL DEFAULT 0;");
            }
        }

        public async Task<List<TaskItem>> LoadTasksAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Tasks
                .Include(x => x.Categories)
                .Include(x => x.Subtasks)
                    .ThenInclude(x => x.Categories)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Id)
                .AsNoTrackingWithIdentityResolution()
                .ToListAsync();
        }

        public async Task<List<TaskCategory>> LoadCategoriesAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Categories
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task SaveTasksAsync(IEnumerable<TaskItem> tasks)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var taskList = tasks.ToList();
            var taskIds = taskList.Select(task => task.Id).ToHashSet();
            var existingTasks = await context.Tasks
                .Where(task => taskIds.Contains(task.Id))
                .Include(task => task.Categories)
                .ToDictionaryAsync(task => task.Id);
            var categoryIds = taskList
                .SelectMany(task => task.Categories)
                .Select(category => category.Id)
                .ToHashSet();
            var categories = await context.Categories
                .Where(category => categoryIds.Contains(category.Id))
                .ToDictionaryAsync(category => category.Id);

            foreach (var task in taskList)
            {
                var categoryReferences = task.Categories
                    .GroupBy(category => category.Id)
                    .Select(group => group.First())
                    .Select(category =>
                    {
                        if (categories.TryGetValue(category.Id, out var existingCategory))
                        {
                            return existingCategory;
                        }

                        context.Categories.Add(category);
                        categories.Add(category.Id, category);
                        return category;
                    })
                    .ToList();

                if (existingTasks.TryGetValue(task.Id, out var existingTask))
                {
                    existingTask.Title = task.Title;
                    existingTask.Description = task.Description;
                    existingTask.SortOrder = task.SortOrder;
                    existingTask.IsCompleted = task.IsCompleted;
                    existingTask.ParentTaskId = task.ParentTaskId;
                    existingTask.Categories.Clear();
                    foreach (var category in categoryReferences)
                    {
                        existingTask.Categories.Add(category);
                    }

                    continue;
                }

                task.Categories = categoryReferences;
                task.Subtasks = new List<TaskItem>();
                task.ParentTask = null;
                context.Tasks.Add(task);
            }

            await context.SaveChangesAsync();
        }

        public async Task SaveCategoriesAsync(IEnumerable<TaskCategory> categories)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var categoryList = categories.ToList();
            var categoryIds = categoryList.Select(category => category.Id).ToHashSet();
            var existingCategoryIds = await context.Categories
                .Where(category => categoryIds.Contains(category.Id))
                .Select(category => category.Id)
                .ToHashSetAsync();

            context.Categories.UpdateRange(categoryList.Where(category => existingCategoryIds.Contains(category.Id)));
            foreach (var category in categoryList.Where(category => !existingCategoryIds.Contains(category.Id)))
            {
                context.Entry(category).State = EntityState.Added;
            }

            await context.SaveChangesAsync();
        }

        public async Task DeleteTaskAsync(Guid taskId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var task = await context.Tasks.FirstOrDefaultAsync(item => item.Id == taskId);
            if (task is null)
            {
                return;
            }

            var subtasks = await context.Tasks.Where(item => item.ParentTaskId == taskId).ToListAsync();
            context.Tasks.RemoveRange(subtasks);
            context.Tasks.Remove(task);
            await context.SaveChangesAsync();
        }

        public async Task DeleteCategoryAsync(Guid categoryId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var category = await context.Categories.FirstOrDefaultAsync(item => item.Id == categoryId);
            if (category is null)
            {
                return;
            }

            context.Categories.Remove(category);
            await context.SaveChangesAsync();
        }
    }
}
