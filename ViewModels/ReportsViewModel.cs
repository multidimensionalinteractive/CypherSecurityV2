using System.Collections.ObjectModel;
using System.Windows.Input;
using CypherSecurity.Models;
using CypherSecurity.Services;

namespace CypherSecurity.ViewModels;

public class ReportsViewModel : BaseViewModel
{
    private readonly IReportService _reportService;
    private bool _isLoading = false;
    private bool _hasReports = false;
    private ScanReport? _selectedReport;

    public ObservableCollection<ScanReport> Reports { get; } = new();

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public bool HasReports
    {
        get => _hasReports;
        set => SetProperty(ref _hasReports, value);
    }

    public ScanReport? SelectedReport
    {
        get => _selectedReport;
        set => SetProperty(ref _selectedReport, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand DeleteReportCommand { get; }
    public ICommand ViewReportCommand { get; }

    public ReportsViewModel()
    {
        _reportService = new ReportService();
        RefreshCommand = new Command(async () => await LoadReportsAsync());
        DeleteReportCommand = new Command<ScanReport>(async (report) => await DeleteReportAsync(report));
        ViewReportCommand = new Command<ScanReport>(async (report) => await ViewReportAsync(report));
        
        _ = LoadReportsAsync();
    }

    private async Task LoadReportsAsync()
    {
        try
        {
            IsLoading = true;
            var reports = await _reportService.GetAllReportsAsync();
            
            Reports.Clear();
            foreach (var report in reports.OrderByDescending(r => r.Timestamp))
            {
                Reports.Add(report);
            }
            
            HasReports = Reports.Count > 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load reports: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task DeleteReportAsync(ScanReport? report)
    {
        if (report == null) return;

        try
        {
            var result = await Shell.Current.DisplayAlert(
                "Delete Report", 
                $"Are you sure you want to delete the {report.ScanTypeDisplayName} report from {report.Timestamp:MM/dd/yyyy HH:mm}?", 
                "Delete", 
                "Cancel");

            if (result)
            {
                await _reportService.DeleteReportAsync(report.Id);
                Reports.Remove(report);
                HasReports = Reports.Count > 0;
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"Failed to delete report: {ex.Message}", "OK");
        }
    }

    private async Task ViewReportAsync(ScanReport? report)
    {
        if (report == null) return;

        try
        {
            var message = report.GenerateSummary();
            await Shell.Current.DisplayAlert($"{report.ScanTypeDisplayName} Report", message, "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"Failed to view report: {ex.Message}", "OK");
        }
    }
}