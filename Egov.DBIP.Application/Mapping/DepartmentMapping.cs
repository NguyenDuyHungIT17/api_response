using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.DTOs.Response;
using Egov.DBIP.Domain.Entities.Category;
using System.Data;

namespace Egov.DBIP.Application.Mapping
{
    public class DepartmentMapping
    {
        public static DepartmentResponse ToResponse(Department department)
        {
            return new DepartmentResponse
            {
                Id = department.Id,
                DepartmentCode = department.DepartmentCode,
                DepartmentName = department.DepartmentName,
                ParentDepartmentId = department.ParentDepartmentId,
                LevelNumber = department.LevelNumber
            };
        }

        public static List<DepartmentResponse> ToResponseList(List<Department> departments)
        {
            return departments.Select(d => ToResponse(d)).ToList();
        }

        public static Department ToEntity(CreateDepartmentRequestDto request)
        {
            return new Department
            {
                DepartmentCode = request.DepartmentCode,
                DepartmentName = request.DepartmentName,
                ParentDepartmentId = request.ParentDepartmentId,
            };
        }

        public static DepartmentResponse FromDataRowToResponse(DataRow row)
        {
            return new DepartmentResponse
            {
                Id = row.Field<int>("Id"),
                DepartmentCode = row.Field<string>("DepartmentCode"),
                DepartmentName = row.Field<string>("DepartmentName"),
                ParentDepartmentId = row.Field<int?>("ParentDepartmentId"),
                LevelNumber = row.Field<int>("LevelNumber")
            };
        }

        public static List<DepartmentResponse> ToResponseList(DataTable dt)
        {
            var list = dt.AsEnumerable().Select(r => new DepartmentResponse
            {
                Id = r.Field<int>("Id"),
                DepartmentCode = r.Field<string>("DepartmentCode"),
                DepartmentName = r.Field<string>("DepartmentName"),
                ParentDepartmentId = r.Field<int?>("ParentDepartmentId"),
                LevelNumber = r.Field<int>("LevelNumber")
            }).ToList();

            return list;
        }

    }
}
