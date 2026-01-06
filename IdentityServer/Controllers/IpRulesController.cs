using Application.Interfaces;
using Application.Requests;
using Domain.Entities.Bussiness;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace IdentityServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class IpRulesController : ControllerBase
    {
        private readonly IIpWhitelistService _ipWhitelistService;

        public IpRulesController(IIpWhitelistService ipWhitelistService)
        {
            _ipWhitelistService = ipWhitelistService;
        }

        /// <summary>
        /// GET /api/iprules - Lấy danh sách rules
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<ClientIpRule>>> GetRules(
            [FromQuery] string? clientId = null)
        {
            var rules = await _ipWhitelistService.GetRulesAsync(clientId);
            return Ok(rules);
        }

        /// <summary>
        /// POST /api/iprules/whitelist - Thêm whitelist
        /// </summary>
        [HttpPost("whitelist")]
        public async Task<IActionResult> AddWhitelist([FromBody] AddIpRuleRequest request)
        {
            await _ipWhitelistService.AddWhitelistAsync(
                request.ClientId,
                request.IpAddress,
                request.Description);

            return Ok(new { message = "IP added to whitelist" });
        }

        /// <summary>
        /// POST /api/iprules/blacklist - Thêm blacklist
        /// </summary>
        [HttpPost("blacklist")]
        public async Task<IActionResult> AddBlacklist([FromBody] AddIpRuleRequest request)
        {
            await _ipWhitelistService.AddBlacklistAsync(
                request.IpAddress,
                request.Description);

            return Ok(new { message = "IP added to blacklist" });
        }

        /// <summary>
        /// DELETE /api/iprules/{id} - Xóa rule
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> RemoveRule(int id)
        {
            await _ipWhitelistService.RemoveRuleAsync(id);
            return NoContent();
        }

        /// <summary>
        /// POST /api/iprules/check - Kiểm tra IP
        /// </summary>
        [HttpPost("check")]
        public async Task<ActionResult> CheckIp([FromBody] CheckIpRequest request)
        {
            var ipAddress = IPAddress.Parse(request.IpAddress);
            var isAllowed = await _ipWhitelistService.IsClientIpAllowedAsync(
                request.ClientId,
                ipAddress);

            return Ok(new
            {
                ip_address = request.IpAddress,
                client_id = request.ClientId,
                is_allowed = isAllowed
            });
        }
    }
}
