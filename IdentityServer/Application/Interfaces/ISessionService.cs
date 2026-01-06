using Application.Responses;

namespace Application.interfaces
{
    public interface ISessionService
    {
        Task<string> CreateSessionAsync(int userId, string refreshTokenId, string ipAddress, string userAgent);
        Task UpdateSessionActivityAsync(string refreshTokenId);
        Task<List<SessionResponse>> GetUserSessionsAsync(int userId);
        Task RevokeSessionAsync(int userId, int sessionId);
        Task RevokeAllSessionsAsync(int userId, int? exceptSessionId = null);
        Task CleanupExpiredSessionsAsync();
    }
}
