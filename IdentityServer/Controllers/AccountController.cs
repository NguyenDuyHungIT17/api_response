using Application.interfaces;
using Application.Requests;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Server.AspNetCore;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("api/account")]
    public class AccountController : IdentityBaseController
    {
        private readonly SignInManager<User> _signInManager;
        private readonly IUserService _userService;

        public AccountController(SignInManager<User> signInManager, IUserService userService)
        {
            _signInManager = signInManager;
            _userService = userService;
        }

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            // For production: return Razor view; here keep minimal
            return Content($@"
            <html><body>
            <form method='post' action='/account/login'>
               <input name='username' placeholder='username' />
               <input name='password' placeholder='password' type='password' />
               <input type='hidden' name='returnUrl' value='{returnUrl ?? ""}' />
               <button type='submit'>Login</button>
            </form></body></html>", "text/html");
        }

        [HttpPost("login")]
        public async Task<IActionResult> LoginPost(LoginRequest loginRequest)
        {
            var ipAddress = GetClientIp();
            var userAgent = GetUserAgent();
            var result = await _userService.LoginAsync(loginRequest, ipAddress, userAgent);

            // After login, redirect back to authorize flow  
            if (!string.IsNullOrEmpty(loginRequest.ReturnUrl) && result.IsSuccess) return Redirect(loginRequest.ReturnUrl);
            return Ok(result);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            // Also sign out of OpenIddict server scheme if needed:
            await HttpContext.SignOutAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            return Ok();
        }
    }
}
