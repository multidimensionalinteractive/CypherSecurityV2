namespace CypherSecurity.Services;

public interface IClamAVService
{
    Task<bool> InitializeAsync();
    Task<ScanResult> ScanFileAsync(string filePath, IProgress<ScanProgress> progress = null, CancellationToken cancellationToken = default);
    Task<ScanResult> ScanDirectoryAsync(string directoryPath, IProgress<ScanProgress> progress = null, CancellationToken cancellationToken = default);
    Task UpdateVirusDefinitionsAsync(IProgress<UpdateProgress> progress = null, CancellationToken cancellationToken = default);
    bool IsInitialized { get; }
}

public class ScanResult
{
    public bool IsClean { get; set; }
    public string? ThreatName { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public DateTime ScanTime { get; set; }
    public long FileSize { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class ScanProgress
{
    public string CurrentFile { get; set; } = string.Empty;
    public int FilesScanned { get; set; }
    public int TotalFiles { get; set; }
    public double PercentageComplete => TotalFiles > 0 ? (double)FilesScanned / TotalFiles * 100 : 0;
    public string Status { get; set; } = string.Empty;
    public long BytesScanned { get; set; }
    public long TotalBytes { get; set; }
}

public class UpdateProgress
{
    public string Status { get; set; } = string.Empty;
    public double PercentageComplete { get; set; }
    public string CurrentDatabase { get; set; } = string.Empty;
}