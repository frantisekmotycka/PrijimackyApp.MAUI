using PrijimackyApp.ViewModels;

namespace PrijimackyApp.Views;

public partial class TestPage : ContentPage
{
    public TestPage(TestViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
