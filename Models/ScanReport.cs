namespace CypherSecurity.Models;

public class ScanReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Timestamp { get; set; }
    public ScanType ScanType { get; set; }
    public string ScanTypeDisplayName => ScanType == ScanType.Quick ? "Quick Scan" : "Full Scan";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public TimeSpan Duration => EndTime - StartTime;
    public string DurationDisplay => Duration.ToString(@"mm\:ss");
    public bool WasCompleted { get; set; }
    public bool WasStopped => !WasCompleted;
    public int TotalFilesScanned { get; set; }
    public int TotalFoldersScanned { get; set; }
    public List<string> ScannedLocations { get; set; } = new();
    public List<string> ThreatsFound { get; set; } = new();
    public int ThreatCount => ThreatsFound.Count;
    public bool IsClean => ThreatCount == 0;
    public string StatusDisplay => IsClean ? "Clean" : $"{ThreatCount} Threat(s) Found";
    public string StatusColor => IsClean ? "#00ff88" : "#ff4444";
    public string Summary { get; set; } = string.Empty;
    
    public string GenerateSummary()
    {
        if (WasStopped)
        {
            var locationsText = ScannedLocations.Count > 0 
                ? $"\n\nLocations scanned:\n{string.Join("\n", ScannedLocations.Take(3))}{(ScannedLocations.Count > 3 ? $"\n... and {ScannedLocations.Count - 3} more" : "")}"
                : "";
                
            Summary = ThreatCount == 0
                ? $"{ScanTypeDisplayName} was stopped by user.\n\nScan Overview:\n• {TotalFilesScanned} files scanned\n• {TotalFoldersScanned} folders processed\n• Duration: {DurationDisplay}\n• No threats detected{locationsText}"
                : $"{ScanTypeDisplayName} was stopped by user.\n\nScan Overview:\n• {TotalFilesScanned} files scanned\n• {TotalFoldersScanned} folders processed\n• Duration: {DurationDisplay}\n• {ThreatCount} threat(s) found:\n\n{string.Join("\n", ThreatsFound.Take(3))}{(ThreatCount > 3 ? $"\n... and {ThreatCount - 3} more" : "")}{locationsText}";
        }
        else
        {
            Summary = ThreatCount == 0 
                ? $"{ScanTypeDisplayName} completed successfully.\n\nNo threats were detected.\nYour system is clean."
                : $"{ScanTypeDisplayName} completed.\n\n{ThreatCount} threat(s) detected:\n\n{string.Join("\n", ThreatsFound.Take(5))}{(ThreatCount > 5 ? $"\n... and {ThreatCount - 5} more" : "")}";
        }
        
        return Summary;
    }
}