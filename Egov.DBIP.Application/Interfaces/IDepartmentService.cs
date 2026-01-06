using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.DTOs.Response;
using Egov.DBIP.Shared.Responses;

namespace Egov.DBIP.Application.Interfaces
{
    public interface IDepartmentService
    {
        Task<ApiResponse<DepartmentResponse>> AddAsync(CreateDepartmentRequestDto request);
        Task<ApiResponse<List<DepartmentResponse>>> GetAllAsync();
        Task<ApiResponse<DepartmentResponse>> GetByIdAsync(int id);
        Task<ApiResponse<DepartmentResponse>> GetByDepartmentCodeAsync(string departmetCode);
        Task<ApiResponse<List<DepartmentResponse>>> GetByLevelNumberAsync(int level);
        //Task<ApiResponse<List<TreeDepartmentResponse>>> GetTreeAsync(int? rootDepartmentId);
        Task<ApiResponse<DepartmentResponse>> UpdateAsync(int id, CreateDepartmentRequestDto request);
        Task<ApiResponse> DeleteAsync(int departmentId, bool confirm);

    }
}
