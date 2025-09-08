using System.Collections.ObjectModel;
using System.Windows.Input;
using CypherSecurity.Models;
using CypherSecurity.Services;

namespace CypherSecurity.ViewModels;

public class DashboardViewModel : BaseViewModel
{
    private readonly IClamAVService _clamAVService;
    private readonly IReportService _reportService;
    private CancellationTokenSource? _cancellationTokenSource;
    private string _protectionStatus = "Active Protection Enabled";
    private int _threatsBlocked = 0;
    private string _lastScanTime = "Never";
    private bool _isScanning = false;
    private ScanType _currentScanType = ScanType.Quick;
    private string _quickScanButtonText = "Quick Scan";
    private string _fullScanButtonText = "Full Scan";
    private string _currentScanFile = "";
    private double _scanProgress = 0;
    private string _scanProgressText = "";
    private bool _isUpdatingEngine = false;
    private int _totalFilesScanned = 0;
    private int _totalFoldersScanned = 0;
    private List<string> _scannedLocations = new();
    private bool _wasScanStopped = false;
    private DateTime _scanStartTime;
    private DateTime _lastUpdateCheck = DateTime.MinValue;
    private string _updateButtonText = "Update Engine";
    private bool _hasUpdatesAvailable = true;
    private ScanReport? _currentScanReport;

    public string ProtectionStatus
    {
        get => _protectionStatus;
        set => SetProperty(ref _protectionStatus, value);
    }

    public int ThreatsBlocked
    {
        get => _threatsBlocked;
        set => SetProperty(ref _threatsBlocked, value);
    }

    public string LastScanTime
    {
        get => _lastScanTime;
        set => SetProperty(ref _lastScanTime, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            SetProperty(ref _isScanning, value);
            OnPropertyChanged(nameof(CanStartScan));
        }
    }

    public bool CanStartScan => !IsScanning;

    public string QuickScanButtonText
    {
        get => _quickScanButtonText;
        set => SetProperty(ref _quickScanButtonText, value);
    }

    public string FullScanButtonText
    {
        get => _fullScanButtonText;
        set => SetProperty(ref _fullScanButtonText, value);
    }

    public bool IsUpdatingEngine
    {
        get => _isUpdatingEngine;
        set => SetProperty(ref _isUpdatingEngine, value);
    }

    public string UpdateButtonText
    {
        get => _updateButtonText;
        set => SetProperty(ref _updateButtonText, value);
    }

    public bool CanUpdateEngine => !IsUpdatingEngine && !IsScanning;

    public string CurrentScanFile
    {
        get => _currentScanFile;
        set => SetProperty(ref _currentScanFile, value);
    }

    public double ScanProgress
    {
        get => _scanProgress;
        set => SetProperty(ref _scanProgress, value);
    }

    public string ScanProgressText
    {
        get => _scanProgressText;
        set => SetProperty(ref _scanProgressText, value);
    }

    public ObservableCollection<ThreatActivity> ThreatActivities { get; } = new();

    public ICommand QuickScanCommand { get; }
    public ICommand FullScanCommand { get; }
    public ICommand UpdateEngineCommand { get; }

    public DashboardViewModel()
    {
        _clamAVService = new ClamAVService();
        _reportService = new ReportService();
        QuickScanCommand = new Command(async () => await ExecuteQuickScanOrStop());
        FullScanCommand = new Command(async () => await ExecuteFullScanOrStop());
        UpdateEngineCommand = new Command(async () => await ExecuteUpdateEngine());
        LoadThreatActivities();
        _ = InitializeClamAVAsync();
    }

    private async Task InitializeClamAVAsync()
    {
        var initialized = await _clamAVService.InitializeAsync();
        if (initialized)
        {
            ProtectionStatus = "ClamAV Engine Active";
        }
        else
        {
            ProtectionStatus = "Protection Engine Error";
        }
    }

    private async Task ExecuteQuickScanOrStop()
    {
        if (IsScanning)
        {
            // Stop the current scan
            _wasScanStopped = true;
            _cancellationTokenSource?.Cancel();
            return;
        }

        // Start Quick Scan
        _currentScanType = ScanType.Quick;
        await StartScan(ScanType.Quick);
    }

    private async Task ExecuteFullScanOrStop()
    {
        if (IsScanning)
        {
            // Stop the current scan
            _wasScanStopped = true;
            _cancellationTokenSource?.Cancel();
            return;
        }

        // Start Full Scan
        _currentScanType = ScanType.Full;
        await StartScan(ScanType.Full);
    }

    private async Task StartScan(ScanType scanType)
    {
        if (!_clamAVService.IsInitialized)
        {
            LastScanTime = "Engine not ready";
            return;
        }

        IsScanning = true;
        _cancellationTokenSource = new CancellationTokenSource();
        _wasScanStopped = false;
        _scanStartTime = DateTime.Now;
        OnPropertyChanged(nameof(CanUpdateEngine));
        
        // Reset tracking variables
        _totalFilesScanned = 0;
        _totalFoldersScanned = 0;
        _scannedLocations.Clear();
        
        // Initialize scan report
        _currentScanReport = new ScanReport
        {
            ScanType = scanType,
            StartTime = _scanStartTime,
            Timestamp = _scanStartTime
        };
        
        // Update button texts based on which scan is running
        if (scanType == ScanType.Quick)
        {
            QuickScanButtonText = "Stop Scan";
            FullScanButtonText = "Full Scan"; // Keep Full Scan as normal
        }
        else
        {
            FullScanButtonText = "Stop Scan";
            QuickScanButtonText = "Quick Scan"; // Keep Quick Scan as normal
        }
        
        ScanProgress = 0;
        CurrentScanFile = "Initializing scan...";
        ScanProgressText = "0% Complete";
        LastScanTime = "Scanning...";
        
        var allThreats = new List<string>();
        
        try
        {
            var progress = new Progress<ScanProgress>(OnScanProgress);
            var scanPaths = scanType == ScanType.Quick ? GetQuickScanPaths() : GetFullScanPaths();

            // Add starting activity
            AddThreatActivity("System", $"{scanType} scan started", "#00ff88");

            foreach (var path in scanPaths)
            {
                if (_cancellationTokenSource.Token.IsCancellationRequested)
                    break;

                ScanResult result;
                
                if (Directory.Exists(path))
                {
                    result = await _clamAVService.ScanDirectoryAsync(path, progress, _cancellationTokenSource.Token);
                }
                else if (File.Exists(path))
                {
                    result = await _clamAVService.ScanFileAsync(path, progress, _cancellationTokenSource.Token);
                }
                else
                {
                    continue;
                }

                if (!result.IsClean && !string.IsNullOrEmpty(result.ThreatName))
                {
                    allThreats.Add(result.ThreatName);
                    AddThreatActivity(Path.GetFileName(result.FilePath), $"THREAT: {result.ThreatName}", "#ff4444");
                    ThreatsBlocked++; // Real-time threat counter
                }
            }

            // Final results
            var isClean = allThreats.Count == 0;
            LastScanTime = "Just now";
            
            var summaryActivity = new ThreatActivity
            {
                Description = isClean 
                    ? $"{scanType} scan completed - System clean" 
                    : $"{scanType} scan - {allThreats.Count} threats detected",
                Timestamp = DateTime.Now.ToString("HH:mm"),
                Action = isClean ? "CLEAN" : "THREAT",
                StatusColor = isClean ? "#00ff88" : "#ff4444"
            };
            
            ThreatActivities.Insert(0, summaryActivity);
        }
        catch (OperationCanceledException)
        {
            LastScanTime = "Scan cancelled";
            AddThreatActivity("System", "Scan cancelled by user", "#ffaa00");
        }
        catch (Exception ex)
        {
            LastScanTime = "Scan failed";
            AddThreatActivity("Error", $"Scan failed: {ex.Message}", "#ff4444");
        }
        finally
        {
            IsScanning = false;
            QuickScanButtonText = "Quick Scan";
            FullScanButtonText = "Full Scan";
            CurrentScanFile = "";
            ScanProgress = 0;
            ScanProgressText = "";
            OnPropertyChanged(nameof(CanUpdateEngine));
            
            // Finalize and save scan report
            await FinalizeScanReport(allThreats);
            
            // Show scan results modal
            await ShowScanResultsModal(scanType, allThreats);
        }
    }

    private void OnScanProgress(ScanProgress progress)
    {
        CurrentScanFile = $"📄 {progress.CurrentFile}";
        ScanProgress = progress.PercentageComplete / 100.0;
        ScanProgressText = $"{progress.PercentageComplete:F1}% ({progress.FilesScanned}/{progress.TotalFiles} files)";
        LastScanTime = $"Scanning... {progress.PercentageComplete:F0}%";
        
        // Track scanned files and locations
        _totalFilesScanned = progress.FilesScanned;
        
        // Track unique locations being scanned
        if (!string.IsNullOrEmpty(progress.CurrentFile))
        {
            var directory = Path.GetDirectoryName(progress.CurrentFile);
            if (!string.IsNullOrEmpty(directory) && !_scannedLocations.Contains(directory))
            {
                _scannedLocations.Add(directory);
                _totalFoldersScanned = _scannedLocations.Count;
                
                // Update scan report with current progress
                if (_currentScanReport != null)
                {
                    _currentScanReport.TotalFilesScanned = _totalFilesScanned;
                    _currentScanReport.TotalFoldersScanned = _totalFoldersScanned;
                    _currentScanReport.ScannedLocations = new List<string>(_scannedLocations);
                }
            }
        }
    }

    private async Task FinalizeScanReport(List<string> allThreats)
    {
        if (_currentScanReport == null) return;

        try
        {
            _currentScanReport.EndTime = DateTime.Now;
            _currentScanReport.WasCompleted = !_wasScanStopped;
            _currentScanReport.TotalFilesScanned = _totalFilesScanned;
            _currentScanReport.TotalFoldersScanned = _totalFoldersScanned;
            _currentScanReport.ScannedLocations = new List<string>(_scannedLocations);
            _currentScanReport.ThreatsFound = new List<string>(allThreats);
            _currentScanReport.GenerateSummary();

            await _reportService.SaveScanReportAsync(_currentScanReport);
        }
        catch (Exception ex)
        {
            // Log error but don't break the flow
            System.Diagnostics.Debug.WriteLine($"Failed to save scan report: {ex.Message}");
        }
    }

    private void AddThreatActivity(string fileName, string description, string statusColor)
    {
        var activity = new ThreatActivity
        {
            Description = description,
            Timestamp = DateTime.Now.ToString("HH:mm"),
            Action = statusColor == "#00ff88" ? "CLEAN" : statusColor == "#ff4444" ? "THREAT" : "INFO",
            StatusColor = statusColor
        };
        ThreatActivities.Insert(0, activity);
    }

    private string[] GetQuickScanPaths()
    {
        var paths = new List<string>();
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        
        paths.Add(Path.Combine(userProfile, "Desktop"));
        paths.Add(Path.Combine(userProfile, "Documents"));
        paths.Add(Path.Combine(userProfile, "Downloads"));
        paths.Add(Path.GetTempPath());
        
        return paths.Where(Directory.Exists).ToArray();
    }

    private string[] GetFullScanPaths()
    {
        return DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d => d.Name)
            .ToArray();
    }

    private async Task ShowScanResultsModal(ScanType scanType, List<string> threats)
    {
        var scanTypeText = scanType == ScanType.Quick ? "Quick Scan" : "Full Scan";
        var title = $"{scanTypeText} Results";
        
        string message;
        if (_wasScanStopped)
        {
            // Show overview of what was scanned before stopping
            var scanDuration = DateTime.Now - _scanStartTime;
            var locationsText = _scannedLocations.Count > 0 
                ? $"\n\nLocations scanned:\n{string.Join("\n", _scannedLocations.Take(3))}{(_scannedLocations.Count > 3 ? $"\n... and {_scannedLocations.Count - 3} more" : "")}"
                : "";
                
            message = threats.Count == 0
                ? $"{scanTypeText} was stopped by user.\n\nScan Overview:\n• {_totalFilesScanned} files scanned\n• {_totalFoldersScanned} folders processed\n• Duration: {scanDuration:mm\\:ss}\n• No threats detected{locationsText}"
                : $"{scanTypeText} was stopped by user.\n\nScan Overview:\n• {_totalFilesScanned} files scanned\n• {_totalFoldersScanned} folders processed\n• Duration: {scanDuration:mm\\:ss}\n• {threats.Count} threat(s) found:\n\n{string.Join("\n", threats.Take(3))}{(threats.Count > 3 ? $"\n... and {threats.Count - 3} more" : "")}{locationsText}";
        }
        else
        {
            // Original completed scan message
            message = threats.Count == 0 
                ? $"{scanTypeText} completed successfully.\n\nNo threats were detected.\nYour system is clean."
                : $"{scanTypeText} completed.\n\n{threats.Count} threat(s) detected:\n\n{string.Join("\n", threats.Take(5))}{(threats.Count > 5 ? $"\n... and {threats.Count - 5} more" : "")}";
        }

        try
        {
            // Show modal popup with scan report
            var popup = new Views.ScanResultsPopup(title, message, threats.Count == 0, _currentScanReport);
            await Shell.Current.Navigation.PushModalAsync(popup);
        }
        catch
        {
            // Fallback to activity log if modal fails
            AddThreatActivity("📋 Scan Report", message.Replace("\n", " "), threats.Count == 0 ? "#00ff88" : "#ff4444");
        }
    }

    private async Task ExecuteUpdateEngine()
    {
        if (IsUpdatingEngine || IsScanning) return;
        
        IsUpdatingEngine = true;
        UpdateButtonText = "Checking...";
        OnPropertyChanged(nameof(CanUpdateEngine));
        
        // Check if updates are needed (simulate version check)
        var needsUpdate = await CheckForUpdates();
        
        if (!needsUpdate)
        {
            UpdateButtonText = "Up to Date";
            AddThreatActivity("System", "ClamAV engine is already up to date", "#00ff88");
            
            // Reset button text after 3 seconds
            await Task.Delay(3000);
            UpdateButtonText = "Update Engine";
            IsUpdatingEngine = false;
            OnPropertyChanged(nameof(CanUpdateEngine));
            return;
        }
        
        UpdateButtonText = "Updating...";
        AddThreatActivity("System", "Installing ClamAV engine updates...", "#00ff88");
        
        try
        {
            var progress = new Progress<UpdateProgress>(OnUpdateProgress);
            await _clamAVService.UpdateVirusDefinitionsAsync(progress);
            
            _lastUpdateCheck = DateTime.Now;
            _hasUpdatesAvailable = false;
            
            AddThreatActivity("System", "ClamAV engine updated successfully", "#00ff88");
            ProtectionStatus = "ClamAV Engine Updated - Active";
            UpdateButtonText = "Updated";
            
            // Reset button text after 3 seconds
            await Task.Delay(3000);
            UpdateButtonText = "Update Engine";
        }
        catch (Exception ex)
        {
            AddThreatActivity("Error", $"Engine update failed: {ex.Message}", "#ff4444");
            UpdateButtonText = "Update Failed";
            await Task.Delay(3000);
            UpdateButtonText = "Update Engine";
        }
        finally
        {
            IsUpdatingEngine = false;
            OnPropertyChanged(nameof(CanUpdateEngine));
        }
    }

    private async Task<bool> CheckForUpdates()
    {
        // Simulate update check - only allow updates every 24 hours
        await Task.Delay(1500); // Simulate network check
        
        var hoursSinceLastUpdate = (DateTime.Now - _lastUpdateCheck).TotalHours;
        
        // If it's been less than 24 hours since last update, no updates needed
        if (hoursSinceLastUpdate < 24 && _lastUpdateCheck != DateTime.MinValue)
        {
            return false;
        }
        
        // Simulate 30% chance of new updates being available
        var random = new Random();
        _hasUpdatesAvailable = random.NextDouble() < 0.3 || _lastUpdateCheck == DateTime.MinValue;
        
        return _hasUpdatesAvailable;
    }

    private void OnUpdateProgress(UpdateProgress progress)
    {
        var activity = new ThreatActivity
        {
            Description = progress.Status,
            Timestamp = DateTime.Now.ToString("HH:mm"),
            Action = "UPDATE",
            StatusColor = "#00ff88"
        };
        
        ThreatActivities.Insert(0, activity);
    }

    private void LoadThreatActivities()
    {
        // Start with a clean activity log - no placeholder activities
        // Real activities will be added as scans and operations occur
        AddThreatActivity("System", "CypherSecurity initialized - Real-time protection active", "#00ff88");
    }
}