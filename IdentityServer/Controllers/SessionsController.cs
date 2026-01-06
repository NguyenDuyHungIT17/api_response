
using Application.interfaces;
using Application.Mapping;
using Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("api/sessions")]
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    public class SessionsController : Controller
    {
        private readonly ISessionService _sessionService;
        private readonly IAuditService _auditService;
        private readonly ILogger<SessionsController> _logger;

        public SessionsController(ISessionService sessionService, IAuditService auditService, ILogger<SessionsController> logger)
        {
            _sessionService = sessionService;
            _auditService = auditService;
            _logger = logger;
        }

        // GET /api/sessions - Get all active sessions for current user
        [HttpGet]
        public async Task<ActionResult<IdentityApiResponse<List<SessionResponse>>>> GetSessions()
        {
            var userId = GetCurrentUserId();
            var sessions = await _sessionService.GetUserSessionsAsync(userId);

            // Mark current session (optional - based on current refresh token)
            // var currentTokenId = GetCurrentRefreshTokenId();
            // var currentSession = sessions.FirstOrDefault(s => s.RefreshTokenId == currentTokenId);
            // if (currentSession != null)
            //     currentSession.IsCurrent = true;

            return Ok(IdentityApiResponse<List<SessionResponse>>.Success(sessions));
        }

        // DELETE /api/sessions/{sessionId} - Revoke specific session
        [HttpDelete("{sessionId:int}")]
        public async Task<ActionResult<IdentityApiResponse>> RevokeSession(int sessionId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _sessionService.RevokeSessionAsync(userId, sessionId);

                await _auditService.LogAsync(
                    userId,
                    "SESSION_REVOKED",
                    "Security",
                    $"Session {sessionId} revoked",
                    GetClientIp(),
                    GetUserAgent(),
                    "Warning"
                );

                return Ok(IdentityApiResponse.Success("Session revoked successfully"));
            }
            catch (InvalidOperationException ex)
            {
                return IdentityApiResponse.Failure(ApiStatusCode.InternalServerError, ex.Message);
            }
        }

        // DELETE /api/sessions/all - Revoke all sessions except current
        [HttpDelete("all")]
        public async Task<ActionResult<IdentityApiResponse>> RevokeAllSessions(
            [FromQuery] bool includeCurrent = false)
        {
            var userId = GetCurrentUserId();

            // Get current session ID to exclude (if needed)
            int? currentSessionId = null;
            if (!includeCurrent)
            {
                currentSessionId = GetCurrentSessionId();
            }

            await _sessionService.RevokeAllSessionsAsync(userId, currentSessionId);

            await _auditService.LogAsync(
                userId,
                "ALL_SESSIONS_REVOKED",
                "Security",
                includeCurrent ? "All sessions revoked including current" : "All other sessions revoked",
                GetClientIp(),
                GetUserAgent(),
                "Warning"
            );

            return Ok(IdentityApiResponse.Success("All sessions revoked successfully"));
        }

        // POST /api/sessions/refresh - Refresh current session (update last accessed)
        [HttpPost("refresh")]
        public async Task<ActionResult<IdentityApiResponse>> RefreshSession()
        {
            // This would be called periodically by client to keep session alive
            // and update LastAccessedAt timestamp

            // var refreshTokenId = GetCurrentRefreshTokenId();
            // await _sessionService.UpdateSessionActivityAsync(refreshTokenId);

            return Ok(IdentityApiResponse.Success("Session refreshed"));
        }

        private int GetCurrentUserId()
        {
            var sub = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(sub))
                throw new UnauthorizedAccessException("Missing sub claim");

            return int.Parse(sub);
        }

        private string GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        private string GetUserAgent() => HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";
        private int? GetCurrentSessionId()
        {
            var sid = User.FindFirst("sid")?.Value ?? User.FindFirst("session_id")?.Value;
            if (int.TryParse(sid, out var id)) return id;
            return null;
        }
    }
}
