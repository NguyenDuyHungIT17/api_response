using Application.interfaces;
using Domain.Entities.AuditLog;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services
{
    public class AuditService : IAuditService
    {
        private readonly IdentityServerDbContext _context;
        private readonly ILogger<AuditService> _logger;

        public AuditService(IdentityServerDbContext context, ILogger<AuditService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<AuditLog>> GetSecurityLogsAsync(DateTime from, DateTime to)
        {
            var securityActions = new[]
        {
            "LOGIN_FAILED",
            "PASSWORD_GRANT_FAILED",
            "TOKEN_REVOKED",
            "ACCOUNT_LOCKED",
            "PASSWORD_CHANGED",
            "SUSPICIOUS_ACTIVITY"
        };

            return await _context.AuditLogs
                .Where(a => a.Timestamp >= from && a.Timestamp <= to)
                .Where(a => securityActions.Contains(a.Action))
                .OrderByDescending(a => a.Timestamp)
                .ToListAsync();
        }

        public async Task<List<AuditLog>> GetUserAuditLogsAsync(int userId, int pageSize = 50)
        {
            return await _context.AuditLogs
           .Where(a => a.UserId == userId)
           .OrderByDescending(a => a.Timestamp)
           .Take(pageSize)
           .ToListAsync();
        }

        public async Task LogAsync(int? userId, string action, string resource, string details, string? ipAddress = null, string? userAgent = null, string severity = "Info", Dictionary<string, string>? metadata = null)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    UserId = userId,
                    Action = action,
                    Resource = resource,
                    Details = details,
                    IpAddress = ipAddress ?? "Unknown",
                    UserAgent = userAgent ?? "Unknown",
                    Severity = severity,
                    Timestamp = DateTime.UtcNow,
                    Metadata = metadata != null ? System.Text.Json.JsonSerializer.Serialize(metadata) : null
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();

                // Log to console/file for real-time monitoring
                var logLevel = severity switch
                {
                    "Error" => LogLevel.Error,
                    "Warning" => LogLevel.Warning,
                    "Info" => LogLevel.Information,
                    _ => LogLevel.Information
                };

                _logger.Log(logLevel,
                    "AUDIT: [{Severity}] User:{UserId} Action:{Action} Resource:{Resource} Details:{Details} IP:{IP}",
                    severity, userId, action, resource, details, ipAddress);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write audit log for action {Action}", action);
            }
        }
    }
}
