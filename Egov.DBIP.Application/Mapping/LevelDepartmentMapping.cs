using Egov.DBIP.Application.DTOs.Request;
using Egov.DBIP.Application.DTOs.Response;
using Egov.DBIP.Domain.Entities.Category;

namespace Egov.DBIP.Application.Mapping
{
    public class LevelDepartmentMapping
    {
        public static LevelDepartmentResponse ToResponse(LevelDepartment levelDepartment)
        {
            return new LevelDepartmentResponse
            {
                id = levelDepartment.Id,
                LevelName = levelDepartment.LevelName,
                LevelNumber = levelDepartment.LevelNumber
            };
        }

        public static List<LevelDepartmentResponse> ToResponseList(List<LevelDepartment> levelDepartments)
        {
            return levelDepartments.Select(ld => ToResponse(ld)).ToList();
        }

        public static LevelDepartment ToEntity(CreateLevelDepartmentRequestDto levelDepartmentResponse)
        {
            return new LevelDepartment
            {
                LevelName = levelDepartmentResponse.LevelName,
                LevelNumber = levelDepartmentResponse.LevelNumber
            };
        }
    }
}
