using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Egov.DBIP.Category.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DepartmentController : ControllerBase
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        /// <summary>
        /// Lấy danh sách tất cả phòng ban.
        /// </summary>
        /// <returns>Danh sách các phòng ban hiện có.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _departmentService.GetAllAsync();
            return Ok(result);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một phòng ban theo ID.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _departmentService.GetByIdAsync(id);
            return Ok(result);
        }

        //    /// <summary>
        //    /// Lấy danh sách phòng ban con của một phòng ban cha.
        //    /// </summary>
        //    [HttpGet("parent/{parentId}")]
        //    public async Task<IActionResult> GetByParent(int parentId)
        //    {
        //        var result = await _departmentService.GetByParentAsync(parentId);
        //        return Ok(result);
        //    }

        /// <summary>
        /// Lấy danh sách phòng ban theo cấp độ 
        /// </summary>
        [HttpGet("by-level/{levelNumber}")]
        public async Task<IActionResult> GetByLevel(int levelNumber)
        {
            var result = await _departmentService.GetByLevelNumberAsync(levelNumber);
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách phòng ban theo cấp Mã
        /// </summary>
        [HttpGet("by-departmentCode/{departmentCode}")]
        public async Task<IActionResult> GetByDepartmentCode(string departmentCode)
        {
            var result = await _departmentService.GetByDepartmentCodeAsync(departmentCode);
            return Ok(result);
        }

        /// <summary>
        /// Thêm mới một phòng ban.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Add([FromBody] CreateDepartmentRequestDto request)
        {
            var result = await _departmentService.AddAsync(request);
            return Ok(result);
        }

        //    /// <summary>
        //    /// Cập nhật thông tin phòng ban.
        //    /// </summary>
        //    [HttpPut("{id}")]
        //    public async Task<IActionResult> Update(int id, [FromBody] CreateDepartmentRequestDto request)
        //    {
        //        var result = await _departmentService.UpdateAsync(id, request);
        //        return Ok(result);
        //    }

        /// <summary>
        /// Xóa phòng ban (và các phòng ban con nếu có).
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(int id, [FromQuery] bool confirm = false)
        {
            var result = await _departmentService.DeleteAsync(id, confirm);
            return Ok(result);
        }

        //    /// <summary>
        //    /// Lấy cây phòng ban con từ một phòng ban gốc
        //    /// </summary>
        //    [HttpGet("tree")]
        //    public async Task<IActionResult> GetTreeAsync([FromQuery] int? id)
        //    {
        //        var result = await _departmentService.GetTreeAsync(id);
        //        return Ok(result);
        //    }
        //}
    }
}
