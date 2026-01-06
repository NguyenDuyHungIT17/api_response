using Domain.Entities.AuditLog;

namespace Application.interfaces
{
    public interface IAuditService
    {
        Task LogAsync(
        int? userId,
        string action,
        string resource,
        string details,
        string? ipAddress = null,
        string? userAgent = null,
        string severity = "Info",
        Dictionary<string, string>? metadata = null);

        Task<List<AuditLog>> GetUserAuditLogsAsync(int userId, int pageSize = 50);
        Task<List<AuditLog>> GetSecurityLogsAsync(DateTime from, DateTime to);
    }
}
