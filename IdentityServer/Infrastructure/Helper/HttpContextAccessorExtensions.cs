using Domain.Entities.Identity;
using System.Security.Claims;

namespace IdentityServer.Infrastructure.Helper
{
    public static class HttpContextAccessorExtensions
    {
        public static string GetUserId(this IHttpContextAccessor _httpContextAccessor)
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SYSTEM";
        }

        public static string GetClientIp(this IHttpContextAccessor _httpContextAccessor)
        {
            return _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }

        public static string GetHeader(this IHttpContextAccessor _httpContextAccessor, string header)
        {
            return _httpContextAccessor.HttpContext?.Request.Headers[header].ToString() ?? "Unknown";
        }
    }
}
