using Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace IdentityServer.Middleware
{
    public class ForcePasswordChangeMiddleware
    {
        private readonly RequestDelegate _next;

        public ForcePasswordChangeMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(
            HttpContext context,
            UserManager<User> userManager)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = await userManager.FindByIdAsync(userId);

                if (user?.IsUsingDefaultPassword == true)
                {
                    // Cho phép access vào endpoint đổi password
                    var allowedPaths = new[]
                    {
                    "/api/usermanagement/change-password",
                    "/api/auth/logout"
                };

                    if (!allowedPaths.Any(p => context.Request.Path.StartsWithSegments(p)))
                    {
                        context.Response.StatusCode = 403;
                        await context.Response.WriteAsJsonAsync(new
                        {
                            message = "You must change your default password before accessing the system",
                            requirePasswordChange = true
                        });
                        return;
                    }
                }
            }

            await _next(context);
        }
    }
}
