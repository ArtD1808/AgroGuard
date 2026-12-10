using AgroGuard.Mobile.ViewModels;

namespace AgroGuard.Mobile.Views;

public partial class HeatGuardPage : ContentPage
{
    private readonly HeatGuardViewModel _viewModel;

    public HeatGuardPage(HeatGuardViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        _viewModel.ChartUpdated += OnChartUpdated;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    private void OnChartUpdated()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            HeatGuardChartView.Invalidate();
            LearningChartView.Invalidate();
        });
    }
}
