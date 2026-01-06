using Application.interfaces;
using Application.Requests;
using Application.Responses;
using Domain.Entities.Identity;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrator")]
    public class RolesController : ControllerBase
    {
        private readonly RoleManager<Role> _roleManager;
        private readonly UserManager<User> _userManager;
        private readonly IdentityServerDbContext _context;
        private readonly IAuditService _auditService;

        public RolesController(RoleManager<Role> roleManager, UserManager<User> userManager, IdentityServerDbContext context, IAuditService auditService)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _context = context;
            _auditService = auditService;
        }

        // GET: api/roles
        [HttpGet]
        public async Task<ActionResult<List<RoleResponse>>> GetRoles()
        {
            var roles = await _roleManager.Roles.ToListAsync();
            var roleResponses = new List<RoleResponse>();

            foreach (var role in roles)
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                roleResponses.Add(new RoleResponse
                {
                    Id = role.Id,
                    Name = role.Name ?? string.Empty,
                    Description = role.Description,
                    CreatedAt = role.CreatedAt,
                    UserCount = usersInRole.Count
                });
            }

            return Ok(roleResponses);
        }

        // GET: api/roles/5
        [HttpGet("{id}")]
        public async Task<ActionResult<RoleResponse>> GetRole(int id)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound(new { message = "Role not found" });
            }

            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
            return Ok(new RoleResponse
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                CreatedAt = role.CreatedAt,
                UserCount = usersInRole.Count
            });
        }

        // POST: api/roles
        [HttpPost]
        public async Task<ActionResult<RoleResponse>> CreateRole([FromBody] CreateRoleRequest request)
        {
            var existingRole = await _roleManager.FindByNameAsync(request.Name);
            if (existingRole != null)
            {
                return BadRequest(new { message = "Role already exists" });
            }

            var role = new Role
            {
                Name = request.Name,
                Description = request.Description
            };

            var result = await _roleManager.CreateAsync(role);
            if (!result.Succeeded)
            {
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
            }

            await _auditService.LogAsync(
                GetCurrentUserId(),
                "CREATE_ROLE",
                "Roles",
                $"Created role: {role.Name}",
                GetClientIp(),
                Request.Headers["User-Agent"]
            );

            return CreatedAtAction(
                nameof(GetRole),
                new { id = role.Id },
                new RoleResponse
                {
                    Id = role.Id,
                    Name = role.Name ?? string.Empty,
                    Description = role.Description,
                    CreatedAt = role.CreatedAt,
                    UserCount = 0
                }
            );
        }

        // PUT: api/roles/5
        [HttpPut("{id}")]
        public async Task<ActionResult<RoleResponse>> UpdateRole(int id, [FromBody] UpdateRoleRequest request)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound(new { message = "Role not found" });
            }

            // Check if new name already exists
            if (role.Name != request.Name)
            {
                var existingRole = await _roleManager.FindByNameAsync(request.Name);
                if (existingRole != null)
                {
                    return BadRequest(new { message = "Role name already exists" });
                }
            }

            role.Name = request.Name;
            role.Description = request.Description;

            var result = await _roleManager.UpdateAsync(role);
            if (!result.Succeeded)
            {
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
            }

            await _auditService.LogAsync(
                GetCurrentUserId(),
                "UPDATE_ROLE",
                "Roles",
                $"Updated role: {role.Name.ToString()}",
                GetClientIp(),
                Request.Headers["User-Agent"]
            );

            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
            return Ok(new RoleResponse
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                CreatedAt = role.CreatedAt,
                UserCount = usersInRole.Count
            });
        }

        // DELETE: api/roles/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRole(int id)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound(new { message = "Role not found" });
            }

            // Check if role has users
            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
            if (usersInRole.Any())
            {
                return BadRequest(new { message = $"Cannot delete role. {usersInRole.Count} users are assigned to this role" });
            }

            // Prevent deleting Administrator role
            if (role.Name == "Administrator")
            {
                return BadRequest(new { message = "Cannot delete Administrator role" });
            }

            var result = await _roleManager.DeleteAsync(role);
            if (!result.Succeeded)
            {
                return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
            }

            await _auditService.LogAsync(
                GetCurrentUserId(),
                "DELETE_ROLE",
                "Roles",
                $"Deleted role: {role.Name}",
                GetClientIp(),
                Request.Headers["User-Agent"]
            );

            return NoContent();
        }

        // GET: api/roles/5/users
        [HttpGet("{id}/users")]
        public async Task<ActionResult<List<UserResponse>>> GetUsersInRole(int id)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null)
            {
                return NotFound(new { message = "Role not found" });
            }

            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
            var userResponses = new List<UserResponse>();

            foreach (var user in usersInRole)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userResponses.Add(new UserResponse
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    FullName = user.FullName,
                    PhoneNumber = user.PhoneNumber,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt,
                    Roles = roles.ToArray()
                });
            }

            return Ok(userResponses);
        }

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
