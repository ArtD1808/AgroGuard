using AgroGuard.Mobile.ViewModels;

namespace AgroGuard.Mobile.Views;

public partial class AlertsPage : ContentPage
{
    public AlertsPage(AlertsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
