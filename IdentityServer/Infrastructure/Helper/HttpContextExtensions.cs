using System.Net;
using System.Security.Claims;

namespace Infrastructure.Helper
{
    public static class HttpContextExtensions
    {
        /// <summary>
        /// Lấy IP Address của client
        /// </summary>
        public static IPAddress? GetClientIpAddress(this HttpContext context)
        {
            // 1. Kiểm tra X-Forwarded-For header (nếu đằng sau proxy/load balancer)
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries);
                if (ips.Length > 0 && IPAddress.TryParse(ips[0].Trim(), out var ip))
                {
                    return ip;
                }
            }

            // 2. Kiểm tra X-Real-IP header (Nginx)
            var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIp) && IPAddress.TryParse(realIp, out var realIpAddress))
            {
                return realIpAddress;
            }

            // 3. Fallback: Remote IP Address
            return context.Connection.RemoteIpAddress;
        }       
    }
}
