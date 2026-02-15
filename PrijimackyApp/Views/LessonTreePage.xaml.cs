using PrijimackyApp.ViewModels;

namespace PrijimackyApp.Views;

public partial class LessonTreePage : ContentPage
{
    public LessonTreePage(LessonTreeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
