using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Egov.DBIP.Category.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LevelDepartmentController : ControllerBase
    {
        private readonly ILevelDepartmentService _levelDepartmentService;

        public LevelDepartmentController(ILevelDepartmentService levelDepartmentService)
        {
            _levelDepartmentService = levelDepartmentService;
        }

        ///// <summary>
        ///// Lấy danh sách tất cả cấp phòng ban
        ///// </summary>
        //[HttpGet]
        //public async Task<IActionResult> GetAll()
        //{
        //    var result = await _levelDepartmentService.GetAllAsync();
        //    return Ok(result);
        //}

        ///// <summary>
        ///// Lấy cấp phòng ban theo tên
        ///// </summary>
        //[HttpGet("by-name/{levelName}")]
        //public async Task<IActionResult> GetByName(string levelName)
        //{
        //    var result = await _levelDepartmentService.GetByNameAsync(levelName);
        //    return Ok(result);
        //}

        ///// <summary>
        ///// Lấy cấp phòng ban theo số cấp
        ///// </summary>
        //[HttpGet("by-number/{levelNumber}")]
        //public async Task<IActionResult> GetByLevelNumber(int levelNumber)
        //{
        //    var result = await _levelDepartmentService.GetByLevelNumberAsync(levelNumber);
        //    return Ok(result);
        //}

        ///// <summary>
        ///// Thêm mới cấp phòng ban
        ///// </summary>
        //[HttpPost]
        //public async Task<IActionResult> Create([FromBody] CreateLevelDepartmentRequestDto request)
        //{
        //    var result = await _levelDepartmentService.AddAsync(request);
        //    return Ok(result);
        //}

        ///// <summary>
        ///// Cập nhật cấp phòng ban theo Id
        ///// </summary>
        //[HttpPut("{levelNumber}")]
        //public async Task<IActionResult> Update(int levelNumber, [FromBody] CreateLevelDepartmentRequestDto request)
        //{
        //    var result = await _levelDepartmentService.UpdateAsync(levelNumber, request);
        //    return Ok(result);
        //}

        ///// <summary>
        ///// Xoá cấp phòng ban theo id
        ///// </summary>
        //[HttpDelete("{levelNumber}")]
        //public async Task<IActionResult> Delete(int levelNumber)
        //{
        //    var result = await _levelDepartmentService.DeleteAsync(levelNumber);
        //    return Ok(result);
        //}
    }
}

