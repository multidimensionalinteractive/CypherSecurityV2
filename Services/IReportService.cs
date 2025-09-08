using CypherSecurity.Models;

namespace CypherSecurity.Services;

public interface IReportService
{
    Task SaveScanReportAsync(ScanReport report);
    Task<List<ScanReport>> GetAllReportsAsync();
    Task<ScanReport?> GetReportByIdAsync(Guid reportId);
    Task DeleteReportAsync(Guid reportId);
    Task<List<ScanReport>> GetRecentReportsAsync(int count = 10);
}