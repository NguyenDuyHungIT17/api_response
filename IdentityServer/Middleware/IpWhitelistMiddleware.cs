using Application.Interfaces;
using Infrastructure.Helper;

namespace IdentityServer.Middleware
{
    public class IpWhitelistMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<IpWhitelistMiddleware> _logger;

        public IpWhitelistMiddleware(
            RequestDelegate next,
            ILogger<IpWhitelistMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(
            HttpContext context,
            IIpWhitelistService ipWhitelistService)
        {
            // Chỉ kiểm tra cho token endpoint
            if (context.Request.Path.StartsWithSegments("/connect/token"))
            {
                var clientIp = context.GetClientIpAddress();
                var clientId = context.Request.Form["client_id"].ToString();

                if (clientIp != null && !string.IsNullOrEmpty(clientId))
                {
                    if (!await ipWhitelistService.IsClientIpAllowedAsync(clientId, clientIp))
                    {
                        _logger.LogWarning(
                            "Blocked request from IP {IpAddress} for client {ClientId}",
                            clientIp, clientId);

                        context.Response.StatusCode = 403;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            error = "access_denied",
                            error_description = "Your IP address is not allowed to access this client."
                        });
                        return;
                    }
                }
            }

            await _next(context);
        }
    }
}
