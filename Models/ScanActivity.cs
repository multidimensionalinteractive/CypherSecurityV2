namespace CypherSecurity.Models;

public class ScanActivity
{
    public DateTime Timestamp { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusColor { get; set; } = string.Empty;
    public string ThreatName { get; set; } = string.Empty;
    public bool HasThreat => !string.IsNullOrEmpty(ThreatName);
    public long FileSize { get; set; }
    public string FilePath { get; set; } = string.Empty;
}