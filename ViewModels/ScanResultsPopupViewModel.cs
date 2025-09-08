using System.Windows.Input;
using CypherSecurity.Models;

namespace CypherSecurity.ViewModels;

public class ScanResultsPopupViewModel : BaseViewModel
{
    private string _title = string.Empty;
    private string _message = string.Empty;
    private string _statusIcon = string.Empty;
    private bool _showViewReportButton;

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }

    public string StatusIcon
    {
        get => _statusIcon;
        set => SetProperty(ref _statusIcon, value);
    }

    public bool ShowViewReportButton
    {
        get => _showViewReportButton;
        set => SetProperty(ref _showViewReportButton, value);
    }

    public ICommand CloseCommand { get; }
    public ICommand ViewReportCommand { get; }

    public ScanResultsPopupViewModel(string title, string message, bool isClean, Action closeAction, ScanReport? scanReport = null)
    {
        Title = title;
        Message = message;
        StatusIcon = isClean ? "✅" : "⚠️";
        CloseCommand = new Command(closeAction);
        ViewReportCommand = new Command(async () => await ViewReportAsync());
        
        ShowViewReportButton = scanReport != null;
    }

    private async Task ViewReportAsync()
    {
        try
        {
            // Navigate to reports page
            await Shell.Current.GoToAsync("//Reports");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to navigate to reports: {ex.Message}");
        }
    }
}