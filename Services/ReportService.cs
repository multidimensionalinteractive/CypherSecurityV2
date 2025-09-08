using System.Text.Json;
using CypherSecurity.Models;

namespace CypherSecurity.Services;

public class ReportService : IReportService
{
    private readonly string _reportsDirectory;
    private readonly string _reportsFilePath;

    public ReportService()
    {
        _reportsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CypherSecurity", "Reports");
        _reportsFilePath = Path.Combine(_reportsDirectory, "scan_reports.json");
        EnsureDirectoryExists();
    }

    private void EnsureDirectoryExists()
    {
        if (!Directory.Exists(_reportsDirectory))
        {
            Directory.CreateDirectory(_reportsDirectory);
        }
    }

    public async Task SaveScanReportAsync(ScanReport report)
    {
        try
        {
            var reports = await GetAllReportsInternalAsync();
            reports.Add(report);
            
            // Keep only the most recent 100 reports to prevent excessive storage
            if (reports.Count > 100)
            {
                reports = reports.OrderByDescending(r => r.Timestamp).Take(100).ToList();
            }
            
            var json = JsonSerializer.Serialize(reports, new JsonSerializerOptions 
            { 
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            
            await File.WriteAllTextAsync(_reportsFilePath, json);
        }
        catch (Exception ex)
        {
            // Log error but don't throw - we don't want to break the scan flow
            System.Diagnostics.Debug.WriteLine($"Failed to save scan report: {ex.Message}");
        }
    }

    public async Task<List<ScanReport>> GetAllReportsAsync()
    {
        return await GetAllReportsInternalAsync();
    }

    private async Task<List<ScanReport>> GetAllReportsInternalAsync()
    {
        try
        {
            if (!File.Exists(_reportsFilePath))
            {
                return new List<ScanReport>();
            }

            var json = await File.ReadAllTextAsync(_reportsFilePath);
            if (string.IsNullOrEmpty(json))
            {
                return new List<ScanReport>();
            }

            var reports = JsonSerializer.Deserialize<List<ScanReport>>(json, new JsonSerializerOptions 
            { 
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            
            return reports ?? new List<ScanReport>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load scan reports: {ex.Message}");
            return new List<ScanReport>();
        }
    }

    public async Task<ScanReport?> GetReportByIdAsync(Guid reportId)
    {
        var reports = await GetAllReportsAsync();
        return reports.FirstOrDefault(r => r.Id == reportId);
    }

    public async Task DeleteReportAsync(Guid reportId)
    {
        try
        {
            var reports = await GetAllReportsInternalAsync();
            var reportToRemove = reports.FirstOrDefault(r => r.Id == reportId);
            
            if (reportToRemove != null)
            {
                reports.Remove(reportToRemove);
                
                var json = JsonSerializer.Serialize(reports, new JsonSerializerOptions 
                { 
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                
                await File.WriteAllTextAsync(_reportsFilePath, json);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to delete scan report: {ex.Message}");
        }
    }

    public async Task<List<ScanReport>> GetRecentReportsAsync(int count = 10)
    {
        var reports = await GetAllReportsAsync();
        return reports.OrderByDescending(r => r.Timestamp).Take(count).ToList();
    }
}