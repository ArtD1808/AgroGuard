using AgroGuard.Mobile.ViewModels;

namespace AgroGuard.Mobile.Views;

public partial class HeatGuardPage : ContentPage
{
    public HeatGuardPage(HeatGuardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
