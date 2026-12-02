using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using uni_todolist.TaskServices.TaskStorage;
using uni_todolist.TaskServices;

namespace uni_todolist
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var databasePath = Path.Combine(FileSystem.AppDataDirectory, "tasks.db");

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services.AddDbContextFactory<AppDbContext>(options =>
                options.UseSqlite($"Data Source={databasePath}"));

            builder.Services
                .AddTransient<ITaskStorage, EfTaskStorage>()
                .AddSingleton<TaskService>()
                .AddSingleton<Services.IDialogService, Services.MauiDialogService>()
                .AddTransient<ViewModels.TaskListViewModel>()
                .AddTransient<ViewModels.TaskDetailViewModel>()
                .AddTransient<ViewModels.CategoryViewModel>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
