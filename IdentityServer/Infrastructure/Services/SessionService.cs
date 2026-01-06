
using Application.interfaces;
using Application.Responses;
using Domain.Entities.Identity;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;

namespace Infrastructure.Services
{
    public class SessionService : ISessionService
    {
        private readonly IdentityServerDbContext _context;
        private readonly IOpenIddictTokenManager _tokenManager;
        private readonly ILogger<SessionService> _logger;

        public SessionService(IdentityServerDbContext context, IOpenIddictTokenManager tokenManager, ILogger<SessionService> logger)
        {
            _context = context;
            _tokenManager = tokenManager;
            _logger = logger;
        }

        public async Task CleanupExpiredSessionsAsync()
        {
            try
            {
                var expiredSessions = await _context.UserSessions
                    .Where(s => s.IsActive && s.ExpiresAt < DateTime.UtcNow)
                    .ToListAsync();

                foreach (var session in expiredSessions)
                {
                    session.IsActive = false;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} expired sessions", expiredSessions.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up expired sessions");
            }
        }

        public async Task<string> CreateSessionAsync(int userId, string refreshTokenId, string ipAddress, string userAgent)
        {
            try
            {
                var deviceName = ParseDeviceName(userAgent);

                var session = new UserSession
                {
                    UserId = userId,
                    RefreshTokenId = refreshTokenId,
                    DeviceName = deviceName,
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    ExpiresAt = DateTime.UtcNow.AddDays(14), // Match refresh token lifetime
                    IsActive = true
                };

                _context.UserSessions.Add(session);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Session created for user {UserId} from {IP} - {Device}",
                    userId, ipAddress, deviceName);

                return session.RefreshTokenId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating session for user {UserId}", userId);
                throw;
            }
        }

        public async Task<List<SessionResponse>> GetUserSessionsAsync(int userId)
        {
            var sessions = await _context.UserSessions
                .Where(s => s.UserId == userId && s.IsActive)
                .OrderByDescending(s => s.LastAccessedAt)
                .ToListAsync();

            return sessions.Select(s => new SessionResponse
            {
                Id = s.Id,
                DeviceName = s.DeviceName,
                IpAddress = s.IpAddress,
                CreatedAt = s.CreatedAt,
                LastAccessedAt = s.LastAccessedAt,
                ExpiresAt = s.ExpiresAt,
                IsCurrent = false // Will be set by controller
            }).ToList();
        }

        public async Task RevokeAllSessionsAsync(int userId, int? exceptSessionId = null)
        {
            var query = _context.UserSessions
                .Where(s => s.UserId == userId && s.IsActive);

            if (exceptSessionId.HasValue)
                query = query.Where(s => s.Id != exceptSessionId.Value);

            var sessions = await query.ToListAsync();

            foreach (var session in sessions)
            {
                await RevokeRefreshTokenAsync(session.RefreshTokenId);
                session.IsActive = false;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Revoked {Count} sessions for user {UserId}", sessions.Count, userId);
        }

        public async Task RevokeSessionAsync(int userId, int sessionId)
        {
            var session = await _context.UserSessions
                .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId && s.IsActive);

            if (session == null)
                throw new InvalidOperationException("Session not found");

            // Revoke refresh token in OpenIddict
            await RevokeRefreshTokenAsync(session.RefreshTokenId);

            // Mark session as inactive
            session.IsActive = false;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Session {SessionId} revoked for user {UserId}", sessionId, userId);
        }

        public async Task UpdateSessionActivityAsync(string refreshTokenId)
        {
            try
            {
                var session = await _context.UserSessions
                    .FirstOrDefaultAsync(s => s.RefreshTokenId == refreshTokenId && s.IsActive);

                if (session != null)
                {
                    session.LastAccessedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating session activity for token {TokenId}", refreshTokenId);
            }
        }

        private static string ParseDeviceName(string userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
                return "Unknown Device";

            // Simple device detection
            if (userAgent.Contains("iPhone"))
                return "iPhone";
            if (userAgent.Contains("iPad"))
                return "iPad";
            if (userAgent.Contains("Android"))
                return "Android Device";
            if (userAgent.Contains("Windows"))
                return "Windows PC";
            if (userAgent.Contains("Mac"))
                return "Mac";
            if (userAgent.Contains("Linux"))
                return "Linux PC";

            // Browser detection
            if (userAgent.Contains("Chrome"))
                return "Chrome Browser";
            if (userAgent.Contains("Firefox"))
                return "Firefox Browser";
            if (userAgent.Contains("Safari"))
                return "Safari Browser";
            if (userAgent.Contains("Edge"))
                return "Edge Browser";

            return "Unknown Device";
        }

        private async Task RevokeRefreshTokenAsync(string refreshTokenId)
        {
            try
            {
                var token = await _tokenManager.FindByIdAsync(refreshTokenId);
                if (token != null)
                {
                    await _tokenManager.TryRevokeAsync(token);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revoking refresh token {TokenId}", refreshTokenId);
            }
        }
    }
}
