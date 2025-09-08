using System.Collections.ObjectModel;
using System.Windows.Input;
using CypherSecurity.Models;
using CypherSecurity.Services;
using Microsoft.Extensions.Logging;

namespace CypherSecurity.ViewModels;

public class RealTimeScanViewModel : BaseViewModel
{
    private readonly IClamAVService _clamAVService;
    private CancellationTokenSource? _cancellationTokenSource;
    private DateTime _scanStartTime;
    private int _totalFilesToScan;

    private bool _isScanning = false;
    private string _currentFile = "Ready to scan";
    private double _scanProgress = 0;
    private string _progressText = "0% Complete";
    private int _filesScanned = 0;
    private int _threatsFound = 0;
    private string _scanSpeed = "0";
    private string _scanStatus = "Ready";
    private bool _hasScanResults = false;
    private string _lastScanSummary = "";
    private string _lastScanResultColor = "#00ff88";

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

    public string CurrentFile
    {
        get => _currentFile;
        set => SetProperty(ref _currentFile, value);
    }

    public double ScanProgress
    {
        get => _scanProgress;
        set => SetProperty(ref _scanProgress, value);
    }

    public string ProgressText
    {
        get => _progressText;
        set => SetProperty(ref _progressText, value);
    }

    public int FilesScanned
    {
        get => _filesScanned;
        set => SetProperty(ref _filesScanned, value);
    }

    public int ThreatsFound
    {
        get => _threatsFound;
        set => SetProperty(ref _threatsFound, value);
    }

    public string ScanSpeed
    {
        get => _scanSpeed;
        set => SetProperty(ref _scanSpeed, value);
    }

    public string ScanStatus
    {
        get => _scanStatus;
        set => SetProperty(ref _scanStatus, value);
    }

    public bool HasScanResults
    {
        get => _hasScanResults;
        set => SetProperty(ref _hasScanResults, value);
    }

    public string LastScanSummary
    {
        get => _lastScanSummary;
        set => SetProperty(ref _lastScanSummary, value);
    }

    public string LastScanResultColor
    {
        get => _lastScanResultColor;
        set => SetProperty(ref _lastScanResultColor, value);
    }

    public ObservableCollection<ScanActivity> ScanActivity { get; } = new();

    public ICommand QuickScanCommand { get; }
    public ICommand FullScanCommand { get; }
    public ICommand StopScanCommand { get; }
    public ICommand ClearActivityCommand { get; }

    public RealTimeScanViewModel()
    {
        _clamAVService = new ClamAVService();
        
        QuickScanCommand = new Command(async () => await ExecuteQuickScan());
        FullScanCommand = new Command(async () => await ExecuteFullScan());
        StopScanCommand = new Command(ExecuteStopScan);
        ClearActivityCommand = new Command(() => ScanActivity.Clear());

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        ScanStatus = "Initializing ClamAV...";
        
        var initialized = await _clamAVService.InitializeAsync();
        
        if (initialized)
        {
            ScanStatus = "ClamAV Ready";
            AddActivity("System", "ClamAV engine initialized", "#00ff88");
        }
        else
        {
            ScanStatus = "ClamAV Initialization Failed";
            AddActivity("System", "Failed to initialize ClamAV", "#ff4444");
        }
    }

    private async Task ExecuteQuickScan()
    {
        if (!_clamAVService.IsInitialized)
        {
            AddActivity("Error", "ClamAV not initialized", "#ff4444");
            return;
        }

        await StartScan(GetQuickScanPaths());
    }

    private async Task ExecuteFullScan()
    {
        if (!_clamAVService.IsInitialized)
        {
            AddActivity("Error", "ClamAV not initialized", "#ff4444");
            return;
        }

        await StartScan(GetFullScanPaths());
    }

    private async Task StartScan(string[] scanPaths)
    {
        if (IsScanning) return;

        IsScanning = true;
        _cancellationTokenSource = new CancellationTokenSource();
        _scanStartTime = DateTime.Now;
        
        ResetScanStats();
        
        try
        {
            var progress = new Progress<ScanProgress>(OnScanProgress);
            var allThreats = new List<string>();

            foreach (var path in scanPaths)
            {
                if (_cancellationTokenSource.Token.IsCancellationRequested)
                    break;

                ScanStatus = $"Scanning: {Path.GetFileName(path)}";
                AddActivity("Info", $"Starting scan of {path}", "#00ff88");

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
                    AddActivity("Warning", $"Path not found: {path}", "#ffaa00");
                    continue;
                }

                if (!result.IsClean && !string.IsNullOrEmpty(result.ThreatName))
                {
                    allThreats.Add(result.ThreatName);
                    AddActivity(Path.GetFileName(result.FilePath), $"THREAT: {result.ThreatName}", "#ff4444", result.ThreatName);
                }
            }

            // Final scan summary
            var scanDuration = DateTime.Now - _scanStartTime;
            var isClean = allThreats.Count == 0;
            
            LastScanSummary = isClean 
                ? $"Scan complete - {FilesScanned} files scanned, no threats found (Duration: {scanDuration:mm\\:ss})"
                : $"Scan complete - {allThreats.Count} threats found in {FilesScanned} files (Duration: {scanDuration:mm\\:ss})";
                
            LastScanResultColor = isClean ? "#00ff88" : "#ff4444";
            HasScanResults = true;
            
            ScanStatus = isClean ? "Scan Complete - System Clean" : $"Scan Complete - {allThreats.Count} Threats Found";
            
            AddActivity("Summary", LastScanSummary, LastScanResultColor);
        }
        catch (OperationCanceledException)
        {
            ScanStatus = "Scan Cancelled";
            AddActivity("Info", "Scan cancelled by user", "#ffaa00");
        }
        catch (Exception ex)
        {
            ScanStatus = $"Scan Error: {ex.Message}";
            AddActivity("Error", $"Scan failed: {ex.Message}", "#ff4444");
        }
        finally
        {
            IsScanning = false;
            CurrentFile = "Scan complete";
            ScanProgress = 1.0;
            ProgressText = "100% Complete";
        }
    }

    private void OnScanProgress(ScanProgress progress)
    {
        CurrentFile = $"📄 {progress.CurrentFile}";
        ScanProgress = progress.PercentageComplete / 100.0;
        ProgressText = $"{progress.PercentageComplete:F1}% Complete";
        FilesScanned = progress.FilesScanned;
        ScanStatus = progress.Status;

        // Calculate scan speed
        var elapsed = DateTime.Now - _scanStartTime;
        if (elapsed.TotalSeconds > 0)
        {
            var speed = FilesScanned / elapsed.TotalSeconds;
            ScanSpeed = speed.ToString("F1");
        }

        // Add activity for each scanned file (limit to prevent spam)
        if (progress.FilesScanned > 0 && progress.FilesScanned % 3 == 0) // Every 3rd file
        {
            AddActivity(progress.CurrentFile, "Scanned", "#00ff88");
        }
    }

    private void ExecuteStopScan()
    {
        _cancellationTokenSource?.Cancel();
        AddActivity("User", "Scan stopped by user", "#ffaa00");
    }

    private void ResetScanStats()
    {
        FilesScanned = 0;
        ThreatsFound = 0;
        ScanSpeed = "0";
        ScanProgress = 0;
        ProgressText = "0% Complete";
        CurrentFile = "Initializing scan...";
    }

    private void AddActivity(string fileName, string status, string statusColor, string threatName = "")
    {
        var activity = new ScanActivity
        {
            Timestamp = DateTime.Now,
            FileName = fileName,
            Status = status,
            StatusColor = statusColor,
            ThreatName = threatName
        };

        // Add to the beginning of the collection for most recent first
        ScanActivity.Insert(0, activity);
        
        // Keep only the last 100 entries to prevent memory issues
        while (ScanActivity.Count > 100)
        {
            ScanActivity.RemoveAt(ScanActivity.Count - 1);
        }

        // Update threat count
        if (!string.IsNullOrEmpty(threatName))
        {
            ThreatsFound++;
        }
    }

    private string[] GetQuickScanPaths()
    {
        // Quick scan targets common system locations and user folders
        var paths = new List<string>();
        
        // Add user desktop, documents, downloads
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        paths.Add(Path.Combine(userProfile, "Desktop"));
        paths.Add(Path.Combine(userProfile, "Documents"));
        paths.Add(Path.Combine(userProfile, "Downloads"));
        
        // Add Windows temp
        paths.Add(Path.GetTempPath());
        
        // Filter to existing paths
        return paths.Where(Directory.Exists).ToArray();
    }

    private string[] GetFullScanPaths()
    {
        // Full scan includes system drives
        var paths = new List<string>();
        
        // Add all logical drives
        var drives = DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d => d.Name)
            .ToArray();
            
        paths.AddRange(drives);
        
        return paths.ToArray();
    }
}