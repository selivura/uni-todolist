using System.Windows.Input;

namespace uni_todolist.Views;

public partial class TaskItemView : ContentView
{
    public static readonly BindableProperty OpenCommandProperty =
        BindableProperty.Create(nameof(OpenCommand), typeof(ICommand), typeof(TaskItemView));

    public static readonly BindableProperty RemoveCommandProperty =
        BindableProperty.Create(nameof(RemoveCommand), typeof(ICommand), typeof(TaskItemView));

    public static readonly BindableProperty MoveUpCommandProperty =
        BindableProperty.Create(nameof(MoveUpCommand), typeof(ICommand), typeof(TaskItemView));

    public static readonly BindableProperty MoveDownCommandProperty =
        BindableProperty.Create(nameof(MoveDownCommand), typeof(ICommand), typeof(TaskItemView));

    public ICommand? OpenCommand
    {
        get => (ICommand?)GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }

    public ICommand? RemoveCommand
    {
        get => (ICommand?)GetValue(RemoveCommandProperty);
        set => SetValue(RemoveCommandProperty, value);
    }

    public ICommand? MoveUpCommand
    {
        get => (ICommand?)GetValue(MoveUpCommandProperty);
        set => SetValue(MoveUpCommandProperty, value);
    }

    public ICommand? MoveDownCommand
    {
        get => (ICommand?)GetValue(MoveDownCommandProperty);
        set => SetValue(MoveDownCommandProperty, value);
    }

    public TaskItemView()
    {
        InitializeComponent();
    }
}
