using Microsoft.Extensions.DependencyInjection;
using uni_todolist.ViewModels;

namespace uni_todolist;

public partial class TaskPage : ContentPage
{
    private TaskDetailViewModel ViewModel => (TaskDetailViewModel)BindingContext;

    public TaskPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetRequiredService<TaskDetailViewModel>()
            ?? throw new InvalidOperationException("The task detail view model is not registered.");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadAsync();
    }
}
