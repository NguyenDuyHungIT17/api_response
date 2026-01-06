using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.DTOs.Response;
using Egov.DBIP.Application.Interfaces;
using Egov.DBIP.Application.Mapping;
using Egov.DBIP.Domain.Entities.Category;
using Egov.DBIP.Infrastructure.Database;
using Egov.DBIP.Shared.Responses;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using System.Data;

namespace Egov.DBIP.Application.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly ILogger<DepartmentService> _logger;
        private readonly AdoHelper _db;

        public DepartmentService(ILogger<DepartmentService> logger, AdoHelper db)
        {
            _logger = logger;
            _db = db;
        }

        public async Task<ApiResponse<DepartmentResponse>> AddAsync(CreateDepartmentRequestDto request)
        {
            await using var tran = await _db.BeginTransactionAsync();
            try
            {
                const string sql = @"SELECT * FROM Departments WHERE DepartmentCode = @DepartmentCode AND IsDeleted = 0";

                var dt = await _db.QueryAsync(sql, new()
                {
                    ["@DepartmentCode"] = request.DepartmentCode
                }, tran);

                if (dt.Rows.Count > 0)
                {
                    return ApiResponse<DepartmentResponse>.Failure(400, "Mã phòng ban đã tồn tại");
                }

                int levelNumber = 1;

                if (request.ParentDepartmentId.HasValue)
                {
                    const string sql_getByParentDepId = @"SELECT * FROM Departments WHERE Id = @ParentDepartmentId AND IsDeleted = 0";

                    var dt_byParentDepId = await _db.QueryAsync(sql_getByParentDepId, new()
                    {
                        ["@ParentDepartmentId"] = request.ParentDepartmentId
                    }, tran);

                    if (dt_byParentDepId.Rows.Count == 0)
                    {
                        return ApiResponse<DepartmentResponse>.Failure(400, $"Phòng ban cha với ID = {request.ParentDepartmentId.Value} không tồn tại.");
                    }

                    levelNumber = Convert.ToInt32(dt_byParentDepId.Rows[0]["LevelNumber"]) + 1;
                }

                const string sql_checkLevel = @"SELECT TOP 1 * FROM LevelDepartments WHERE LevelNumber = @LevelNumber";

                var dt_level = await _db.QueryAsync(sql_checkLevel, new()
                {
                    ["@LevelNumber"] = levelNumber
                }, tran);

                if (dt_level.Rows.Count == 0)
                {
                    return ApiResponse<DepartmentResponse>.Failure(500, "Cấp phòng ban chưa tồn tại");
                }

                var department = DepartmentMapping.ToEntity(request);
                department.LevelNumber = levelNumber;
                department.CreatedAt = DateTime.UtcNow;
                department.UpdatedAt = DateTime.UtcNow;
                department.IsDeleted = false;

                const string sql_insert = @" INSERT INTO Departments (DepartmentName, DepartmentCode, ParentDepartmentId, LevelNumber, CreatedAt, UpdatedAt, IsDeleted)
                                             OUTPUT INSERTED.Idsql
                                             VALUES (@DepartmentName, @DepartmentCode, @ParentDepartmentId, @LevelNumber, @CreatedAt, @UpdatedAt, @IsDeleted)";

                var newId = await _db.ExecuteScalarAsync(sql_insert, new()
                {
                    ["@DepartmentName"] = department.DepartmentName,
                    ["@DepartmentCode"] = department.DepartmentCode,
                    ["@ParentDepartmentId"] = (object?)department.ParentDepartmentId ?? DBNull.Value,
                    ["@LevelNumber"] = department.LevelNumber,
                    ["@CreatedAt"] = department.CreatedAt,
                    ["@UpdatedAt"] = department.UpdatedAt,
                    ["@IsDeleted"] = department.IsDeleted
                }, tran);
                
                department.Id = Convert.ToInt32(newId);
                await UpdateInfoTreeDepartmentAsync(department, tran);

                await tran.CommitAsync();

                var response = DepartmentMapping.ToResponse(department);
                return ApiResponse<DepartmentResponse>.Success(response, "Thêm phòng ban thành công.");
            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi thêm phòng ban");
                return ApiResponse<DepartmentResponse>.Failure(500, "Lỗi hệ thống khi thêm phòng ban.");
            }
        }

        public async Task<ApiResponse> DeleteAsync(int departmentId, bool confirm)
        {
            await using var tran = await _db.BeginTransactionAsync();
            try
            {
                const string sqlCheck = @"SELECT Id FROM Departments WHERE Id = @Id AND IsDeleted = 0";

                var dt = await _db.QueryAsync(sqlCheck, new()
                {
                    ["@Id"] = departmentId
                }, null);

                if (dt.Rows.Count == 0)
                {
                    return ApiResponse.Failure(404, "Không tìm thấy phòng ban.");
                }
                if (!confirm)
                {
                    return ApiResponse.Success("Chưa thể xóa phòng ban, vì không xác nhận.");
                }

                try
                {
                    const string sqlDeleteSelf = @"UPDATE Departments SET IsDeleted = 1, UpdatedAt = GETDATE() WHERE Id = @Id";

                    await _db.ExecuteNonQueryAsync(sqlDeleteSelf, new()
                    {
                        ["@Id"] = departmentId
                    }, tran);

                    await UpdateIsDeleteChildrenDepartment(departmentId, tran);

                    await tran.CommitAsync();

                    return ApiResponse.Success("Xóa phòng ban và các phòng ban con thành công.");
                }
                catch (Exception exInner)
                {
                    await tran.RollbackAsync();
                    _logger.LogError(exInner, "Lỗi  khi xoá phòng ban");
                    return ApiResponse.Failure(500, "Lỗi khi xoá phòng ban.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xoá phòng ban");
                return ApiResponse.Failure(500, "Lỗi hệ thống khi xoá phòng ban.");
            }
        }

        public async Task<ApiResponse<List<DepartmentResponse>>> GetAllAsync()
        {
            try
            {
                const string sql = "SELECT * FROM Departments WHERE IsDeleted = 0";

                var dt = await _db.QueryAsync(sql, null, null);

                if (dt.Rows.Count == 0)
                {
                    return ApiResponse<List<DepartmentResponse>>.Failure(404, "Không tìm thấy phòng ban nào");
                }

                var list = DepartmentMapping.ToResponseList(dt);

                return ApiResponse<List<DepartmentResponse>>.Success(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xem danh sách phòng ban");
                return ApiResponse<List<DepartmentResponse>>.Failure(500, "Lỗi khi xem danh sách phòng ban");
            }
        }

        public async Task<ApiResponse<DepartmentResponse>> GetByDepartmentCodeAsync(string departmetCode)
        {
            try
            {
                const string sql = @"SELECT * FROM Departments WHERE DepartmentCode = @departmentCode AND IsDeleted = 0";
                var dt = await _db.QueryAsync(sql, new()
                {
                    ["@departmentCode"] = departmetCode
                }, null);

                if (dt.Rows.Count == 0)
                {
                    return ApiResponse<DepartmentResponse>.Failure(404, "Không tìm thấy phòng ban có mã");
                }

                var r = dt.Rows[0];
                var result = DepartmentMapping.FromDataRowToResponse(dt.Rows[0]);

                return ApiResponse<DepartmentResponse>.Success(result);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy phòng ban");
                return ApiResponse<DepartmentResponse>.Failure(500, "Lỗi khi lấy thông tin chi tiết phòng ban");
            }
        }

        public async Task<ApiResponse<DepartmentResponse>> GetByIdAsync(int id)
        {
            try
            {
                const string sql = @"SELECT * FROM Departments WHERE Id = @Id AND IsDeleted = 0";

                var dt = await _db.QueryAsync(sql, new()
                {
                    ["@Id"] = id
                }, null);

                if (dt.Rows.Count == 0)
                {
                    return ApiResponse<DepartmentResponse>.Failure(404, "Không tìm thấy phòng ban");
                }
        
                var result = DepartmentMapping.FromDataRowToResponse(dt.Rows[0]);

                return ApiResponse<DepartmentResponse>.Success(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy phòng ban");
                return ApiResponse<DepartmentResponse>.Failure(500, "Lỗi khi lấy thông tin chi tiết phòng ban");
            }
        }

        public async Task<ApiResponse<List<DepartmentResponse>>> GetByLevelNumberAsync(int levelNumber)
        {
            try
            {
                const string sql = @"SELECT * FROM Departments WHERE LevelNumber = @levelNumber AND IsDeleted = 0";

                var dt = await _db.QueryAsync(sql, new()
                {
                    ["@LevelNumber"] = levelNumber
                }, null);

                if (dt.Rows.Count == 0)
                {
                    return ApiResponse<List<DepartmentResponse>>.Failure(404, "Không tìm thấy phòng ban");
                }

                var result = DepartmentMapping.ToResponseList(dt);

                return ApiResponse<List<DepartmentResponse>>.Success(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy phòng ban");
                return ApiResponse<List<DepartmentResponse>>.Failure(500, "Lỗi khi lấy thông tin chi tiết phòng ban");
            }
        }

        public async Task<ApiResponse<DepartmentResponse>> UpdateAsync(int id, CreateDepartmentRequestDto request)
        {
            await using var tran = await _db.BeginTransactionAsync();
            try
            {
                string sql = "SELECT * FROM Departments WHERE Id = @Id AND IsDeleted = 0";
                var dt = await _db.QueryAsync(sql, new()
                {
                    ["id"] = id
                }, null);

                if (dt.Rows.Count == 0)
                {
                    return ApiResponse<DepartmentResponse>.Failure(404, "Không tìm thấy phòng ban");
                }

                var oldParentId = Convert.ToInt32(dt.Rows[0]["ParentDepartmentId"]);
                var levelNumber = Convert.ToInt32(dt.Rows[0]["LevelNumber"]);

                if (request.ParentDepartmentId.HasValue)
                {
                    const string sql_getByParentDepId = @"SELECT * FROM Departments WHERE Id = @ParentDepartmentId AND IsDeleted = 0";

                    var dt_byParentDepId = await _db.QueryAsync(sql_getByParentDepId, new()
                    {
                        ["@ParentDepartmentId"] = request.ParentDepartmentId
                    }, tran);

                    if (dt_byParentDepId.Rows.Count == 0)
                    {
                        return ApiResponse<DepartmentResponse>.Failure(400, $"Phòng ban cha với ID = {request.ParentDepartmentId.Value} không tồn tại.");
                    }

                    levelNumber = Convert.ToInt32(dt_byParentDepId.Rows[0]["LevelNumber"]) + 1;
                }

                const string sqlUpdate = @"UPDATE Departments SET DepartmentName = @DepartmentName, DepartmentCode = @DepartmentCode,
                                                                ParentDepartmentId = @ParentDepartmentId, 
                                                                  LevelNumber = @LevelNumber,UpdatedAt = @UpdatedAt WHERE Id = @Id";

                await _db.ExecuteNonQueryAsync(sqlUpdate, new()
                {
                    ["@DepartmentName"] = request.DepartmentName,
                    ["@DepartmentCode"] = request.DepartmentCode,
                    ["@ParentDepartmentId"] = request.ParentDepartmentId,
                    ["@LevelNumber"] = levelNumber,
                    ["@UpdatedAt"] = DateTime.Now
                }, tran);

                await tran.CommitAsync();

                return ApiResponse<DepartmentResponse>.Success(new DepartmentResponse
                {
                    Id = id,
                    DepartmentName = request.DepartmentName,
                    DepartmentCode = request.DepartmentCode,
                    ParentDepartmentId = request.ParentDepartmentId,
                    LevelNumber = levelNumber
                }, "Cập nhật phòng ban thành công.");

            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                _logger.LogError("Lỗi hệ thống khi cập nhật phòng");
                return ApiResponse<DepartmentResponse>.Failure(500, "Lỗi hệ thống khi cập nhật phòng ban");
            }
        }

        private async Task UpdateInfoTreeDepartmentAsync(Department department, SqlTransaction tran)
        {
            try
            {
                const string sql_delete = @"DELETE FROM TreeDepartments WHERE DescendantId = @DescendantId";
                await _db.ExecuteNonQueryAsync(sql_delete, new()
                {
                    ["@DescendantId"] = department.Id
                }, tran);

                const string sql_insertSelf = @"INSERT INTO TreeDepartments
                                        (AncestorId, DescendantId, TreeLevel, IsDeleted, CreatedAt, UpdatedAt)
                                        VALUES (@AncestorId, @DescendantId, @TreeLevel, @IsDeleted, @CreatedAt, @UpdatedAt)";

                await _db.ExecuteNonQueryAsync(sql_insertSelf, new()
                {
                    ["@AncestorId"] = department.Id,
                    ["@DescendantId"] = department.Id,
                    ["@TreeLevel"] = 0,
                    ["@IsDeleted"] = false,
                    ["@CreatedAt"] = DateTime.Now,
                    ["@UpdatedAt"] = DateTime.Now
                }, tran);

                if (department.ParentDepartmentId.HasValue)
                {
                    const string sql_getAncestors = @"SELECT AncestorId, TreeLevel 
                                              FROM TreeDepartments
                                              WHERE DescendantId = @ParentId";

                    var dt = await _db.QueryAsync(sql_getAncestors, new()
                    {
                        ["@ParentId"] = department.ParentDepartmentId.Value
                    }, tran);

                    foreach (DataRow row in dt.Rows)
                    {
                        const string sql_insertAncestor = @"INSERT INTO TreeDepartments
                                                    (AncestorId, DescendantId, TreeLevel, IsDeleted, CreatedAt, UpdatedAt)
                                                    VALUES (@AncestorId, @DescendantId, @TreeLevel, @IsDeleted, @CreatedAt, @UpdatedAt)";

                        await _db.ExecuteNonQueryAsync(sql_insertAncestor, new()
                        {
                            ["@AncestorId"] = Convert.ToInt32(row["AncestorId"]),
                            ["@DescendantId"] = department.Id,
                            ["@TreeLevel"] = Convert.ToInt32(row["TreeLevel"]) + 1,
                            ["@IsDeleted"] = false,
                            ["@CreatedAt"] = DateTime.Now,
                            ["@UpdatedAt"] = DateTime.Now
                        }, tran);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm mới quan hệ TreeDepartment");
            }
        }

        private async Task UpdateIsDeleteChildrenDepartment(int parentId, SqlTransaction tran)
        {
            try
            {
                const string sqlGetChildren = @"SELECT Id FROM Departments WHERE ParentDepartmentId = @ParentId AND IsDeleted = 0";

                var dt = await _db.QueryAsync(sqlGetChildren, new()
                {
                    ["@ParentId"] = parentId
                }, tran);

                foreach (DataRow row in dt.Rows)
                {
                    int childId = Convert.ToInt32(row["Id"]);

                    const string sqlDeleteChild = @"UPDATE Departments SET IsDeleted = 1, UpdatedAt = GETDATE() WHERE Id = @Id";

                    await _db.ExecuteNonQueryAsync(sqlDeleteChild, new()
                    {
                        ["@Id"] = childId
                    }, tran);

                    await UpdateIsDeleteChildrenDepartment(childId, tran);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xoá phòng ban con");
            }
        }


    }
}
