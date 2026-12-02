using Microsoft.Extensions.DependencyInjection;
using uni_todolist.ViewModels;

namespace uni_todolist;

public partial class CategoryPage : ContentPage
{
    public CategoryPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetRequiredService<CategoryViewModel>()
            ?? throw new InvalidOperationException("The category view model is not registered.");
    }
}
