using Microsoft.Extensions.DependencyInjection;
using uni_todolist.ViewModels;

namespace uni_todolist;

public partial class MainPage : ContentPage
{
    private TaskListViewModel ViewModel => (TaskListViewModel)BindingContext;

    public MainPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetRequiredService<TaskListViewModel>()
            ?? throw new InvalidOperationException("The task list view model is not registered.");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.RefreshAsync();
    }
}
