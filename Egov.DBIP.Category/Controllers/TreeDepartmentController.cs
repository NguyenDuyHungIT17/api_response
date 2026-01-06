using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Egov.DBIP.Category.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TreeDepartmentController : ControllerBase
    {
        private readonly ITreeDepartmentService _treeDepartmentService;

        public TreeDepartmentController(ITreeDepartmentService treeDepartmentService)
        {
            _treeDepartmentService = treeDepartmentService;
        }

        /// <summary>
        /// Lấy cây phòng ban con từ một phòng ban gốc
        /// </summary>
        //[HttpGet("tree")]
        //public async Task<IActionResult> GetTreeAsync([FromQuery] int? id)
        //{
        //    var result = await _treeDepartmentService.GetTreeAsync(id);
        //    return Ok(result);
        //}
    }
}
