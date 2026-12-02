using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using uni_todolist.TaskServices;
using uni_todolist.TaskServices.TaskStorage;

namespace uni_todolist.Tests;

[TestFixture]
public sealed class TaskStorageTests
{
    private SqliteConnection _connection = null!;
    private ServiceProvider _services = null!;
    private EfTaskStorage _storage = null!;

    [SetUp]
    public async Task SetUpAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var serviceCollection = new ServiceCollection();
        serviceCollection.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(_connection));
        _services = serviceCollection.BuildServiceProvider();
        _storage = new EfTaskStorage(_services.GetRequiredService<IDbContextFactory<AppDbContext>>());

        await _storage.InitializeDatabaseAsync();
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task InitializeDatabase_CreatesExpectedSchema()
    {
        await using var context = await CreateContextAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await context.Database.CanConnectAsync(), Is.True);
            Assert.That(await context.Tasks.CountAsync(), Is.Zero);
            Assert.That(await context.Categories.CountAsync(), Is.Zero);
        }
    }

    [Test]
    public async Task SaveAndLoad_PreservesTaskFieldsRelationshipsAndOrder()
    {
        var category = new TaskCategory { Name = "Work", ColorHex = "#112233" };
        var parent = new TaskItem
        {
            Title = "Parent",
            Description = "Details",
            IsCompleted = true,
            SortOrder = 1,
            Categories = [category]
        };
        var subtask = new TaskItem
        {
            Title = "Child",
            ParentTaskId = parent.Id,
            SortOrder = 0,
            Categories = [category]
        };
        var other = new TaskItem { Title = "Other", SortOrder = 0 };

        await _storage.SaveTasksAsync([parent, subtask, other]);
        await _storage.SaveCategoriesAsync([category]);

        var loaded = await _storage.LoadTasksAsync();
        var loadedParent = loaded.Single(task => task.Id == parent.Id);

        Assert.That(loaded.Where(task => task.ParentTaskId is null).Select(task => task.Title), Is.EqualTo(["Other", "Parent"]));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(loaded.Count, Is.EqualTo(3));
            Assert.That(loadedParent.Description, Is.EqualTo("Details"));
            Assert.That(loadedParent.IsCompleted, Is.True);
            Assert.That(loadedParent.Categories.Single().Name, Is.EqualTo("Work"));
            Assert.That(loadedParent.Subtasks.Single().Title, Is.EqualTo("Child"));
            Assert.That(loadedParent.Subtasks.Single().Categories.Single().ColorHex, Is.EqualTo("#112233"));
        }
    }

    [Test]
    public async Task SaveTasks_UpdatesExistingTaskAndReplacesCategoryAssignments()
    {
        var firstCategory = new TaskCategory { Name = "First", ColorHex = "#111111" };
        var secondCategory = new TaskCategory { Name = "Second", ColorHex = "#222222" };
        var task = new TaskItem { Title = "Original", Categories = [firstCategory] };
        await _storage.SaveTasksAsync([task]);

        task.Title = "Updated";
        task.IsCompleted = true;
        task.SortOrder = 4;
        task.Categories = [secondCategory];
        await _storage.SaveTasksAsync([task]);

        var loaded = (await _storage.LoadTasksAsync()).Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(loaded.Title, Is.EqualTo("Updated"));
            Assert.That(loaded.IsCompleted, Is.True);
            Assert.That(loaded.SortOrder, Is.EqualTo(4));
            Assert.That(loaded.Categories.Select(category => category.Name), Is.EqualTo(["Second"]));
        }
    }

    [Test]
    public async Task DeleteTask_RemovesTaskAndDirectSubtasks()
    {
        var parent = new TaskItem { Title = "Parent" };
        var child = new TaskItem { Title = "Child", ParentTaskId = parent.Id };
        await _storage.SaveTasksAsync([parent, child]);

        await _storage.DeleteTaskAsync(parent.Id);

        Assert.That(await _storage.LoadTasksAsync(), Is.Empty);
    }

    [Test]
    public async Task DeleteCategory_RemovesCategoryButLeavesTasks()
    {
        var category = new TaskCategory { Name = "To remove", ColorHex = "#ABCDEF" };
        var task = new TaskItem { Title = "Task", Categories = [category] };
        await _storage.SaveTasksAsync([task]);
        await _storage.SaveCategoriesAsync([category]);

        await _storage.DeleteCategoryAsync(category.Id);

        Assert.That(await _storage.LoadCategoriesAsync(), Is.Empty);
        Assert.That((await _storage.LoadTasksAsync()).Single().Title, Is.EqualTo("Task"));
    }

    private async Task<AppDbContext> CreateContextAsync() =>
        await _services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContextAsync();
}

[TestFixture]
public sealed class TaskServiceTests
{
    [Test]
    public async Task InitializeAsync_LoadsTasksAndCategoriesFromStorage()
    {
        var task = new TaskItem { Title = "Loaded" };
        var category = new TaskCategory { Name = "Loaded category" };
        var storage = new FakeTaskStorage([task], [category]);
        var service = new TaskService(storage);

        await service.InitializeAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(service.Tasks, Is.EqualTo(new[] { task }));
            Assert.That(service.Categories, Is.EqualTo(new[] { category }));
            Assert.That(storage.InitializeCalls, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task SaveTaskOrder_AssignsSequentialOrderAndSavesBothCollections()
    {
        var first = new TaskItem { Title = "First", SortOrder = 9 };
        var second = new TaskItem { Title = "Second", SortOrder = 9 };
        var storage = new FakeTaskStorage([first, second], []);
        var service = new TaskService(storage);
        await service.InitializeAsync();

        await service.SaveTaskOrderAsync([second, first]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second.SortOrder, Is.EqualTo(0));
            Assert.That(first.SortOrder, Is.EqualTo(1));
            Assert.That(storage.SavedTasks.Single(task => task.Id == second.Id).SortOrder, Is.EqualTo(0));
            Assert.That(storage.SavedCategories, Is.Empty);
        }
    }

    [Test]
    public async Task RemoveTask_RemovesTaskFromMemoryAndStorage()
    {
        var task = new TaskItem { Title = "Remove me" };
        var storage = new FakeTaskStorage([task], []);
        var service = new TaskService(storage);
        await service.InitializeAsync();

        await service.RemoveTaskAsync(task);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(service.Tasks, Is.Empty);
            Assert.That(storage.DeletedTaskId, Is.EqualTo(task.Id));
        }
    }

    private sealed class FakeTaskStorage : ITaskStorage
    {
        private readonly List<TaskItem> _tasks;
        private readonly List<TaskCategory> _categories;
        public int InitializeCalls { get; private set; }
        public List<TaskItem> SavedTasks { get; private set; } = [];
        public List<TaskCategory> SavedCategories { get; private set; } = [];
        public Guid? DeletedTaskId { get; private set; }

        public FakeTaskStorage(List<TaskItem> tasks, List<TaskCategory> categories)
        {
            _tasks = tasks;
            _categories = categories;
        }

        public Task InitializeDatabaseAsync()
        {
            InitializeCalls++;
            return Task.CompletedTask;
        }

        public Task<List<TaskItem>> LoadTasksAsync() => Task.FromResult(_tasks);
        public Task<List<TaskCategory>> LoadCategoriesAsync() => Task.FromResult(_categories);
        public Task SaveTasksAsync(IEnumerable<TaskItem> values)
        {
            SavedTasks = values.ToList();
            return Task.CompletedTask;
        }

        public Task SaveCategoriesAsync(IEnumerable<TaskCategory> values)
        {
            SavedCategories = values.ToList();
            return Task.CompletedTask;
        }

        public Task DeleteTaskAsync(Guid taskId)
        {
            DeletedTaskId = taskId;
            return Task.CompletedTask;
        }

        public Task DeleteCategoryAsync(Guid categoryId) => Task.CompletedTask;
    }
}
