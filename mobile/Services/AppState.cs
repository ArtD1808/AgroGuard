using AgroGuard.Mobile.Models;

namespace AgroGuard.Mobile.Services;

public sealed class AppState
{
    public int SelectedGreenhouseId { get; set; }
    public string SelectedGreenhouseName { get; set; } = string.Empty;
    public string CurrentUsername { get; set; } = string.Empty;
    public string FarmerFullName { get; set; } = string.Empty;
    public string TempUnit { get; set; } = "C";
    public string Language { get; set; } = "ru";
    public DashboardDto? LastCachedDashboard { get; set; }

    public string FormatTemp(double celsius)
    {
        if (TempUnit == "F")
        {
            var f = celsius * 9.0 / 5.0 + 32.0;
            return $"{f:0.0} °F";
        }
        return $"{celsius:0.0} °C";
    }

    public void ResetForLogout()
    {
        SelectedGreenhouseId = 0;
        SelectedGreenhouseName = string.Empty;
        CurrentUsername = string.Empty;
        FarmerFullName = string.Empty;
        LastCachedDashboard = null;
    }
}
