using Application.Interfaces;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class IdentityPolicyController : ControllerBase
    {
        private readonly IIdentityPolicyService _settingsService;

        public IdentityPolicyController(IIdentityPolicyService settingsService)
        {
            _settingsService = settingsService;
        }

        [HttpGet]
        public async Task<ActionResult<IdentityPolicy>> GetSettings()
        {
            var settings = await _settingsService.GetSettingsAsync();
            return Ok(settings);
        }

        [HttpPut]
        public async Task<ActionResult<IdentityPolicy>> UpdateSettings([FromBody] IdentityPolicy settings)
        {
            var updated = await _settingsService.UpdateSettingsAsync(settings);
            return Ok(updated);
        }
    }
}
