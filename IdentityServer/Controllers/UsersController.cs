using Application.interfaces;
using Application.Mapping;
using Application.Requests;
using Application.Responses;
using Domain.Entities.Identity;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<Role> _roleManager;
        private readonly IdentityServerDbContext _context;
        private readonly IUserService _userService;
        private readonly IAuditService _auditService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(UserManager<User> userManager, RoleManager<Role> roleManager, IdentityServerDbContext context, IAuditService auditService, ILogger<UsersController> logger, IUserService userService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _auditService = auditService;
            _logger = logger;
            _userService = userService;
        }

        // GET: api/users
        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<IdentityApiResponse<IdentityPagedResponse<UserResponse>>>> GetUsers(
            UserFilterRequest userFilterRequest)
        {
            var result = await _userService.GetUsersAsync(userFilterRequest);

            return Ok(result);
        }

        // GET: api/users/5
        [HttpGet("{id}")]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<IdentityApiResponse<UserResponse>>> GetUser(string id)
        {
            var result = await _userService.GetUserByIdAsync(id);
            return Ok(result);
        }

        // GET: api/users/me
        [HttpGet("me")]
        public async Task<ActionResult<IdentityApiResponse<UserResponse>>> GetCurrentUser()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _userService.GetUserByIdAsync(userId);
            return Ok(result);
        }

        // POST: api/users
        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<IdentityApiResponse<UserResponse>>> CreateUser([FromBody] CreateUserRequest request)
        {
            var result = await _userService.CreateUserAsync(request, GetCurrentUserId());
            return Ok(result);
        }

        // PUT: api/users/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<IdentityApiResponse<UserResponse>>> UpdateUser(int id, [FromBody] UpdateUserRequest request)
        {
            var result = await _userService.UpdateUserAsync(id, request, GetCurrentUserId());
            return Ok(result);
        }

        // DELETE: api/users/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            // Prevent deleting yourself
            if (user.Id == GetCurrentUserId())
            {
                return BadRequest(new { message = "Cannot delete your own account" });
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
            }

            await _auditService.LogAsync(
                GetCurrentUserId(),
                "DELETE_USER",
                "Users",
                $"Deleted user: {user.Email}",
                GetClientIp(),
                Request.Headers["User-Agent"]
            );

            return NoContent();
        }

        // POST: api/users/5/change-password
        [HttpPost("{id}/change-password")]
        public async Task<ActionResult<IdentityApiResponse>> ChangePassword(int id, [FromBody] ChangePasswordRequest request)
        {
            // Users can only change their own password unless they're admin
            var currentUserId = GetCurrentUserId();
            if (currentUserId != id && !User.IsInRole("Administrator"))
            {
                return IdentityApiResponse.Failure(ApiStatusCode.Forbidden, "Forbidden");
            }

            var result = await _userService.ChangePasswordAsync(id, request);
            return Ok(result);
        }

        // POST: api/users/reset-password
        [HttpPost("reset-password")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            var result = await _userService.ResetPasswordAsync(request);    

            return Ok(result);
        }

        // POST: api/users/5/roles
        [HttpPost("{id}/roles")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> AssignRoles(int id, [FromBody] AssignRoleRequest request)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            // Remove all current roles
            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

            // Add new roles
            var validRoles = new List<string>();
            foreach (var roleName in request.Roles)
            {
                if (await _roleManager.RoleExistsAsync(roleName))
                {
                    validRoles.Add(roleName);
                }
            }

            if (validRoles.Any())
            {
                await _userManager.AddToRolesAsync(user, validRoles);
            }

            await _auditService.LogAsync(
                GetCurrentUserId(),
                "ASSIGN_ROLES",
                "Users",
                $"Roles updated for user: {user.Email}. New roles: {string.Join(", ", validRoles)}",
                GetClientIp(),
                Request.Headers["User-Agent"]
            );

            return Ok(new { message = "Roles assigned successfully", roles = validRoles });
        }

        // POST: api/users/5/activate
        [HttpPost("{id}/activate")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> ActivateUser(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            user.IsActive = true;
            await _userManager.UpdateAsync(user);

            await _auditService.LogAsync(
                GetCurrentUserId(),
                "ACTIVATE_USER",
                "Users",
                $"Activated user: {user.Email}",
                GetClientIp(),
                Request.Headers["User-Agent"]
            );

            return Ok(new { message = "User activated successfully" });
        }

        // POST: api/users/5/deactivate
        [HttpPost("{id}/deactivate")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeactivateUser(int id)
        {
            var result = await _userService.DeactivateUserAsync(id);

            return Ok(result);
        }

        // Helper methods

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out var userId) ? userId : 0;
        }

        private string GetClientIp()
        {
            return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }
    }
}
