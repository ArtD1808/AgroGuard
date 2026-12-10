using AgroGuard.Mobile.ViewModels;

namespace AgroGuard.Mobile.Views;

public partial class HistoryPage : ContentPage
{
    private readonly HistoryViewModel _viewModel;

    public HistoryPage(HistoryViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        _viewModel.ChartsUpdated += OnChartsUpdated;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    private void OnChartsUpdated()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            TempChartView.Invalidate();
            SoilChartView.Invalidate();
        });
    }
}
