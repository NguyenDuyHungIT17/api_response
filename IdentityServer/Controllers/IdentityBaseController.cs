using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Controllers
{
    public class IdentityBaseController : ControllerBase
    {
        public string GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        public string GetUserAgent() => HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";
    }
}
