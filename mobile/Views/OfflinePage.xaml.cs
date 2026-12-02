using AgroGuard.Mobile.ViewModels;

namespace AgroGuard.Mobile.Views;

public partial class OfflinePage : ContentPage
{
    private readonly OfflineViewModel _viewModel;

    public OfflinePage(OfflineViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCachedSnapshot();
    }
}
